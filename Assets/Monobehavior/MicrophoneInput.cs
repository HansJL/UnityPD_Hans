using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Captures live microphone input and routes it through the AudioSource on this
/// GameObject. When used with LibPdInstance, the mic signal reaches adc~ via the
/// looping mic AudioClip before libpd_process_float runs. With silenceOutput enabled,
/// this script clears the buffer after LibPdInstance so analysis-only patches do not
/// monitor the mic to the speakers.
/// </summary>
[RequireComponent(typeof(AudioSource))]
[DefaultExecutionOrder(100)]
public class MicrophoneInput : MonoBehaviour
{
    [Header("Microphone Settings")]
    [Tooltip("Select a microphone from the dropdown. When empty, the first device is used.")]
    [MicrophoneDevice]
    [SerializeField] private string deviceName = "";

    [Tooltip("Ring buffer length in seconds passed to Microphone.Start.")]
    [SerializeField] [Min(1)] private int bufferLengthSec = 1;

    [Tooltip("When enabled, silences speaker output after LibPdInstance processes the buffer.")]
    [SerializeField] private bool silenceOutput = true;

    [SerializeField] private bool startOnAwake = true;

    [Header("Levels")]
    [Tooltip("Peak of the microphone clip. This is the signal Unity got from the interface.")]
    [Range(0f, 1f)]
    [SerializeField] private float inputLevel;

    [Tooltip("Peak leaving this AudioSource after the patch. Stays at 0 while micBuf is empty.")]
    [Range(0f, 1f)]
    [SerializeField] private float outputLevel;

    private AudioSource audioSource;
    private float[] levelScratch;
    private float inputPeak;
    private float outputPeak;
    private string activeDevice;
    private bool isRecording;
    private AudioClip micClip;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    void Start()
    {
        if (startOnAwake)
            StartCoroutine(StartMicrophoneRoutine());
    }

    void Update()
    {
        inputLevel = ReadMicPeak();
        outputLevel = outputPeak;
    }

    void OnDisable()
    {
        StopMicrophone();
    }

    public void StartMicrophone()
    {
        StartCoroutine(StartMicrophoneRoutine());
    }

    public void StopMicrophone()
    {
        if (!isRecording)
            return;

        if (audioSource != null && audioSource.isPlaying)
            audioSource.Stop();

        if (!string.IsNullOrEmpty(activeDevice))
            Microphone.End(activeDevice);

        isRecording = false;
        activeDevice = null;
    }

    private IEnumerator StartMicrophoneRoutine()
    {
        if (isRecording)
            yield break;

#if UNITY_ANDROID || UNITY_IOS
        if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);

            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
            {
                Debug.LogError($"[{nameof(MicrophoneInput)}] Microphone permission denied on {gameObject.name}.");
                yield break;
            }
        }
#endif

        if (Microphone.devices.Length == 0)
        {
            Debug.LogError($"[{nameof(MicrophoneInput)}] No microphone found on {gameObject.name}.");
            yield break;
        }

        activeDevice = ResolveDeviceName();
        int sampleRate = ResolveSampleRate(activeDevice);
        micClip = Microphone.Start(activeDevice, true, bufferLengthSec, sampleRate);

        if (micClip == null)
        {
            Debug.LogError($"[{nameof(MicrophoneInput)}] Microphone.Start failed on {gameObject.name}.");
            yield break;
        }

        int waitFrames = 0;
        while (Microphone.GetPosition(activeDevice) <= 0)
        {
            waitFrames++;
            if (waitFrames > 600)
            {
                Debug.LogError($"[{nameof(MicrophoneInput)}] Microphone never reported samples on {gameObject.name}.");
                yield break;
            }
            yield return null;
        }

        audioSource.clip = micClip;
        audioSource.loop = true;
        audioSource.playOnAwake = true;

        isRecording = true;

        if (!audioSource.isPlaying)
            audioSource.Play();
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        float peak = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float sample = data[i];
            if (sample < 0f)
                sample = -sample;
            if (sample > peak)
                peak = sample;
        }

        if (peak > outputPeak)
            outputPeak = peak;
        else
            outputPeak *= 0.9f;

        if (!silenceOutput || !isRecording)
            return;

        Array.Clear(data, 0, data.Length);
    }

    private float ReadMicPeak()
    {
        if (micClip == null || !isRecording || string.IsNullOrEmpty(activeDevice))
        {
            inputPeak *= 0.9f;
            return inputPeak;
        }

        int channels = micClip.channels;
        const int frames = 512;
        int floats = frames * channels;
        if (levelScratch == null || levelScratch.Length != floats)
            levelScratch = new float[floats];

        int pos = Microphone.GetPosition(activeDevice) - frames;
        if (pos < 0)
            pos += micClip.samples;

        if (pos < 0 || !micClip.GetData(levelScratch, pos))
        {
            inputPeak *= 0.9f;
            return inputPeak;
        }

        float peak = 0f;
        for (int i = 0; i < levelScratch.Length; i++)
        {
            float sample = levelScratch[i];
            if (sample < 0f)
                sample = -sample;
            if (sample > peak)
                peak = sample;
        }

        if (peak > inputPeak)
            inputPeak = peak;
        else
            inputPeak *= 0.85f;

        return inputPeak;
    }

    private string ResolveDeviceName()
    {
        if (!string.IsNullOrEmpty(deviceName))
        {
            if (Array.IndexOf(Microphone.devices, deviceName) >= 0)
                return deviceName;

            foreach (string device in Microphone.devices)
            {
                if (device.IndexOf(deviceName, StringComparison.OrdinalIgnoreCase) >= 0)
                    return device;
            }

            Debug.LogWarning($"[{nameof(MicrophoneInput)}] Device '{deviceName}' not found. Available: {string.Join(", ", Microphone.devices)}. Using first device.");
        }

        return Microphone.devices[0];
    }

    private int ResolveSampleRate(string device)
    {
        Microphone.GetDeviceCaps(device, out int minFreq, out int maxFreq);
        int preferred = AudioSettings.outputSampleRate;
        int chosen = preferred;

        if (maxFreq > 0)
        {
            if (preferred < minFreq || preferred > maxFreq)
            {
                chosen = maxFreq >= 44100 ? 44100 : maxFreq;
                if (chosen < minFreq)
                    chosen = minFreq;
            }
        }

        if (chosen != preferred)
        {
            Debug.LogWarning($"[{nameof(MicrophoneInput)}] Device '{device}' supports {minFreq}-{maxFreq} Hz. Using {chosen} Hz instead of Unity output rate {preferred} Hz.");
        }

        return chosen;
    }
}
