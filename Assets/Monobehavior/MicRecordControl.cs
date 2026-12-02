using UnityEngine;

/// <summary>
/// Starts and stops <c>micRecord.pd</c> by sending <c>start</c> and <c>stop</c>
/// to the <c>micrec</c> receive on a <see cref="LibPdInstance"/>.
/// Playback floats go to <c>playSpeed</c>, <c>playStartPoint</c>, and <c>playEndPoint</c>
/// only when the value changes, and again when the patch becomes loaded.
/// Input level is measured before <see cref="LibPdInstance"/> replaces the buffer.
/// </summary>
[DefaultExecutionOrder(-50)]
public class MicRecordControl : MonoBehaviour
{
    private const string PlaySpeedReceiver = "playSpeed";
    private const string PlayStartReceiver = "playStartPoint";
    private const string PlayEndReceiver = "playEndPoint";

    [SerializeField] private LibPdInstance pdInstance;

    [Tooltip("Pd receive name. micRecord.pd listens on micrec.")]
    [SerializeField] private string receiver = "micrec";

    [SerializeField] private bool useKeys = true;
    [SerializeField] private KeyCode startKey = KeyCode.R;
    [SerializeField] private KeyCode stopKey = KeyCode.S;

    [SerializeField] private bool recording;

    [Header("Input")]
    [Tooltip("Peak of this AudioSource before the patch replaces it. Moves when Unity hears the microphone.")]
    [Range(0f, 1f)]
    [SerializeField] private float inputLevel;

    [SerializeField] private int inputChannels;

    private float inputPeak;

    [Header("Playback")]
    [Tooltip("Playback rate sent to playSpeed. 1 is normal, negative plays backward.")]
    [Range(-2f, 2f)]
    [SerializeField] private float playSpeed = 1f;

    [Tooltip("Normalized read start sent to playStartPoint.")]
    [Range(0f, 1f)]
    [SerializeField] private float playStartPoint;

    [Tooltip("Normalized read end sent to playEndPoint.")]
    [Range(0f, 1f)]
    [SerializeField] private float playEndPoint = 1f;

    private bool playbackSent;
    private float sentPlaySpeed;
    private float sentPlayStartPoint;
    private float sentPlayEndPoint;

    void Update()
    {
        if (useKeys)
        {
            if (Input.GetKeyDown(startKey))
                StartRecording();

            if (Input.GetKeyDown(stopKey))
                StopRecording();
        }

        SendPlaybackIfChanged();
        inputLevel = inputPeak;
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        inputChannels = channels;
        float peak = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float sample = data[i];
            if (sample < 0f)
                sample = -sample;
            if (sample > peak)
                peak = sample;
        }

        if (peak > inputPeak)
            inputPeak = peak;
        else
            inputPeak *= 0.9f;
    }

    [ContextMenu("Start Recording")]
    public void StartRecording()
    {
        if (Send("start"))
            recording = true;
    }

    [ContextMenu("Stop Recording")]
    public void StopRecording()
    {
        if (Send("stop"))
            recording = false;
    }

    private void SendPlaybackIfChanged()
    {
        if (pdInstance == null || !pdInstance.loaded)
        {
            playbackSent = false;
            return;
        }

        playSpeed = Mathf.Clamp(playSpeed, -2f, 2f);
        playStartPoint = Mathf.Clamp01(playStartPoint);
        playEndPoint = Mathf.Clamp01(playEndPoint);

        if (!playbackSent || playSpeed != sentPlaySpeed)
        {
            pdInstance.SendFloat(PlaySpeedReceiver, playSpeed);
            sentPlaySpeed = playSpeed;
        }

        if (!playbackSent || playStartPoint != sentPlayStartPoint)
        {
            pdInstance.SendFloat(PlayStartReceiver, playStartPoint);
            sentPlayStartPoint = playStartPoint;
        }

        if (!playbackSent || playEndPoint != sentPlayEndPoint)
        {
            pdInstance.SendFloat(PlayEndReceiver, playEndPoint);
            sentPlayEndPoint = playEndPoint;
        }

        playbackSent = true;
    }

    private bool Send(string symbol)
    {
        if (pdInstance == null)
        {
            Debug.LogWarning($"[{nameof(MicRecordControl)}] Assign a LibPdInstance on {gameObject.name}.");
            return false;
        }

        if (!pdInstance.loaded)
        {
            Debug.LogWarning($"[{nameof(MicRecordControl)}] Patch is not loaded yet on {pdInstance.name}.");
            return false;
        }

        // [route start stop] matches the selector. SendSymbol delivers
        // "symbol start", which route drops, so tabwrite~ never records.
        pdInstance.SendMessage(receiver, symbol);
        return true;
    }
}
