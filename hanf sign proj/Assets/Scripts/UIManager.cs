using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ASLSignDetection
{
    /// <summary>
    /// Manages the complete presentation UI.
    /// Connects webcam controls, detection status, big letter display, confidence bars,
    /// dwell commit progress, assembled word & sentence output, voice readout, and metrics.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Subsystem References")]
        [SerializeField] private WebcamManager webcamManager;
        [SerializeField] private MediaPipeManager mediaPipeManager;
        [SerializeField] private HandLandmarkExtractor landmarkExtractor;
        [SerializeField] private SignLanguageClassifier classifier;
        [SerializeField] private PredictionSmoother smoother;
        [SerializeField] private HandSkeletonRenderer skeletonRenderer;
        [SerializeField] private WordAssembler wordAssembler;

        [Header("Display Elements - Sign Recognition")]
        [Tooltip("Displays the big detected letter ('A', 'B', ... 'Z' or '-').")]
        [SerializeField] private Text detectedLetterText;

        [Tooltip("Displays the confidence percentage ('96%').")]
        [SerializeField] private Text confidenceText;

        [Tooltip("Visual fill bar representing confidence level (0 to 1).")]
        [SerializeField] private Image confidenceBar;

        [Tooltip("Displays system and hand detection status ('Hand Detected', etc.).")]
        [SerializeField] private Text statusText;

        [Tooltip("Displays real-time camera and processing framerate.")]
        [SerializeField] private Text fpsText;

        [Tooltip("Displays neural inference latency in milliseconds.")]
        [SerializeField] private Text latencyText;

        [Tooltip("Displays detected handedness ('Right Hand' / 'Left Hand').")]
        [SerializeField] private Text handednessText;

        [Header("Display Elements - Word & Sentence Output")]
        [Tooltip("Displays the assembled word merged from detected letters (e.g. 'HELLO').")]
        [SerializeField] private Text formedWordText;

        [Tooltip("Displays the accumulated sentence history (e.g. 'HELLO WORLD').")]
        [SerializeField] private Text formedSentenceText;

        [Tooltip("Visual fill bar showing dwell commit progress towards the next letter.")]
        [SerializeField] private Image commitProgressBar;

        [Tooltip("Text status of the dwell commit timer (e.g. 'Holding H: 75%').")]
        [SerializeField] private Text commitProgressText;

        [Header("Camera & Sign Controls")]
        [SerializeField] private Button startCameraButton;
        [SerializeField] private Button stopCameraButton;
        [SerializeField] private Button clearSignButton;
        [SerializeField] private Toggle debugSkeletonToggle;

        [Header("Word Assembly Buttons")]
        [SerializeField] private Button spaceButton;
        [SerializeField] private Button backspaceButton;
        [SerializeField] private Button clearWordButton;
        [SerializeField] private Button clearAllButton;
        [SerializeField] private Button speakButton;
        [SerializeField] private Button commitNowButton;

        [Header("Debug Panel")]
        [SerializeField] private GameObject debugPanel;
        [SerializeField] private Text debugCoordinatesText;

        [Header("Styling Colors")]
        [SerializeField] private Color confidentColor = new Color(0.15f, 0.90f, 0.45f); // Bright green
        [SerializeField] private Color lowConfidenceColor = new Color(1.0f, 0.70f, 0.20f); // Amber / orange
        [SerializeField] private Color unknownColor = new Color(0.6f, 0.65f, 0.75f); // Gray
        [SerializeField] private Color wordPulseColor = new Color(0.2f, 0.95f, 1.0f); // Bright cyan pulse

        // FPS calculation
        private float frameCount = 0;
        private float dt = 0f;
        private float fps = 30f;
        private Coroutine pulseCoroutine;

        private void Start()
        {
            // Bind Camera & Base Buttons
            if (startCameraButton != null)
                startCameraButton.onClick.AddListener(OnStartCameraClicked);

            if (stopCameraButton != null)
                stopCameraButton.onClick.AddListener(OnStopCameraClicked);

            if (clearSignButton != null)
                clearSignButton.onClick.AddListener(OnClearSignClicked);

            if (debugSkeletonToggle != null)
            {
                debugSkeletonToggle.onValueChanged.AddListener(OnSkeletonToggleChanged);
                if (skeletonRenderer != null)
                    debugSkeletonToggle.isOn = skeletonRenderer.ShowSkeleton;
            }

            // Bind Word Assembly Buttons
            if (spaceButton != null)
                spaceButton.onClick.AddListener(OnSpaceClicked);

            if (backspaceButton != null)
                backspaceButton.onClick.AddListener(OnBackspaceClicked);

            if (clearWordButton != null)
                clearWordButton.onClick.AddListener(OnClearWordClicked);

            if (clearAllButton != null)
                clearAllButton.onClick.AddListener(OnClearAllClicked);

            if (speakButton != null)
                speakButton.onClick.AddListener(OnSpeakClicked);

            if (commitNowButton != null)
                commitNowButton.onClick.AddListener(OnCommitNowClicked);

            // Bind Event Listeners
            if (mediaPipeManager != null)
            {
                mediaPipeManager.OnHandDataReceived += OnHandDataReceived;
                mediaPipeManager.OnVideoFrameReceived += OnVideoFrameReceived;
                mediaPipeManager.OnStatusChanged += UpdateStatusText;
            }

            if (smoother != null)
            {
                smoother.OnStablePredictionChanged += OnStablePredictionChanged;
            }

            if (webcamManager != null)
            {
                webcamManager.OnCameraError += OnCameraError;
            }

            if (wordAssembler != null)
            {
                wordAssembler.OnWordUpdated += OnWordUpdated;
                wordAssembler.OnDwellProgressUpdated += OnDwellProgressUpdated;
                wordAssembler.OnLetterCommitted += OnLetterCommitted;
            }

            // Set Initial UI State
            ResetDisplay();
            UpdateStatusText("Ready. Press START CAMERA.");
        }

        private void Update()
        {
            // FPS calculation
            frameCount++;
            dt += Time.unscaledDeltaTime;
            if (dt > 0.5f)
            {
                fps = frameCount / dt;
                frameCount = 0;
                dt = 0f;
                if (fpsText != null)
                {
                    fpsText.text = $"FPS: {Mathf.RoundToInt(fps)}";
                }
            }
        }

        private void OnHandDataReceived(HandTrackingData handData)
        {
            if (handData == null) return;

            bool detected = handData.hand_detected;

            // Update Handedness text
            if (handednessText != null)
            {
                handednessText.text = detected ? $"{handData.handedness} Hand" : "No Hand";
            }

            // Notify word assembler of hand presence
            if (wordAssembler != null)
            {
                wordAssembler.SetHandDetected(detected);
            }

            // Update Skeleton Overlay
            if (skeletonRenderer != null)
            {
                skeletonRenderer.UpdateSkeleton(handData);
            }

            // If a valid hand is present, run the classification pipeline
            if (detected && landmarkExtractor != null && classifier != null && smoother != null)
            {
                float[] features = landmarkExtractor.ExtractFeatures(handData);
                if (features != null)
                {
                    ClassificationResult rawResult = classifier.Classify(features, handData);
                    smoother.ProcessFrame(rawResult);

                    if (latencyText != null)
                    {
                        latencyText.text = $"Inference: {rawResult.InferenceTimeMs:F2} ms";
                    }

                    // Update debug readout if panel active
                    if (debugPanel != null && debugPanel.activeSelf && debugCoordinatesText != null)
                    {
                        UpdateDebugReadout(handData, rawResult);
                    }
                }
            }
            else
            {
                // Hand lost: trigger unknown in smoother
                if (smoother != null)
                {
                    smoother.ProcessFrame(ClassificationResult.Unknown());
                }
            }
        }

        private void OnStablePredictionChanged(string letter, float confidence, bool isConfident)
        {
            if (detectedLetterText != null)
            {
                detectedLetterText.text = letter;
                detectedLetterText.color = isConfident ? confidentColor : (letter == "Unknown" ? unknownColor : lowConfidenceColor);
            }

            int confPercent = Mathf.RoundToInt(confidence * 100f);
            if (confidenceText != null)
            {
                confidenceText.text = $"{confPercent}%";
                confidenceText.color = isConfident ? confidentColor : lowConfidenceColor;
            }

            if (confidenceBar != null)
            {
                confidenceBar.fillAmount = confidence;
                confidenceBar.color = isConfident ? confidentColor : lowConfidenceColor;
            }

            // Forward to WordAssembler to accumulate into word
            if (wordAssembler != null)
            {
                wordAssembler.ProcessLetterPrediction(letter, confidence, isConfident);
            }
        }

        private void OnWordUpdated(string currentWord, string fullSentence)
        {
            if (formedWordText != null)
            {
                formedWordText.text = string.IsNullOrEmpty(currentWord) ? "-" : currentWord;
            }

            if (formedSentenceText != null)
            {
                string combinedSentence = "";
                if (!string.IsNullOrEmpty(fullSentence) && !string.IsNullOrEmpty(currentWord))
                {
                    combinedSentence = $"{fullSentence} {currentWord}";
                }
                else if (!string.IsNullOrEmpty(fullSentence))
                {
                    combinedSentence = fullSentence;
                }
                else if (!string.IsNullOrEmpty(currentWord))
                {
                    combinedSentence = currentWord;
                }

                formedSentenceText.text = string.IsNullOrEmpty(combinedSentence) ? "Sentence: (empty)" : $"Sentence: {combinedSentence}";
            }
        }

        private void OnDwellProgressUpdated(float progress, string candidateLetter, float currentSec, float targetSec)
        {
            if (commitProgressBar != null)
            {
                commitProgressBar.fillAmount = progress;
            }

            if (commitProgressText != null)
            {
                if (progress > 0f && !string.IsNullOrEmpty(candidateLetter))
                {
                    commitProgressText.text = $"Holding '{candidateLetter}' to commit: {currentSec:F1}s / {targetSec:F1}s ({Mathf.RoundToInt(progress * 100f)}%)";
                }
                else
                {
                    commitProgressText.text = $"Keep sign steady for {targetSec:F0}s to commit letter";
                }
            }
        }

        private void OnLetterCommitted(string letter)
        {
            if (formedWordText != null)
            {
                if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
                pulseCoroutine = StartCoroutine(PulseWordDisplay());
            }
        }

        private IEnumerator PulseWordDisplay()
        {
            if (formedWordText == null) yield break;
            Color original = formedWordText.color;
            formedWordText.color = new Color(1f, 0.95f, 0.3f); // Golden yellow flash
            yield return new WaitForSeconds(0.2f);
            formedWordText.color = original;
        }

        private void OnVideoFrameReceived(Texture2D frameTex)
        {
            if (webcamManager != null && webcamManager.DisplayImage != null && frameTex != null)
            {
                webcamManager.DisplayImage.texture = frameTex;
                webcamManager.DisplayImage.color = Color.white;
            }
        }

        private void OnStartCameraClicked()
        {
            Debug.Log("[UIManager] START CAMERA clicked.");
            if (webcamManager != null)
                webcamManager.StartCamera();

            if (mediaPipeManager != null)
            {
                mediaPipeManager.StartListening();
                mediaPipeManager.StartPythonBridge();
            }

            UpdateStatusText("Camera active. Detecting hands...");
        }

        private void OnStopCameraClicked()
        {
            Debug.Log("[UIManager] STOP CAMERA clicked.");
            if (webcamManager != null)
                webcamManager.StopCamera();

            if (mediaPipeManager != null)
                mediaPipeManager.StopPythonBridge();

            if (skeletonRenderer != null)
                skeletonRenderer.SetVisible(false);

            ResetDisplay();
            UpdateStatusText("Camera Stopped.");
        }

        private void OnClearSignClicked()
        {
            Debug.Log("[UIManager] CLEAR SIGN clicked.");
            if (smoother != null)
                smoother.Clear();

            ResetDisplay();
        }

        private void OnSpaceClicked()
        {
            if (wordAssembler != null) wordAssembler.AddSpace();
        }

        private void OnBackspaceClicked()
        {
            if (wordAssembler != null) wordAssembler.Backspace();
        }

        private void OnClearWordClicked()
        {
            if (wordAssembler != null) wordAssembler.ClearWord();
        }

        private void OnClearAllClicked()
        {
            if (wordAssembler != null) wordAssembler.ClearAll();
        }

        private void OnSpeakClicked()
        {
            if (wordAssembler != null) wordAssembler.Speak();
        }

        private void OnCommitNowClicked()
        {
            if (wordAssembler != null) wordAssembler.CommitCurrentCandidateImmediately();
        }

        private void OnSkeletonToggleChanged(bool isEnabled)
        {
            if (skeletonRenderer != null)
                skeletonRenderer.ShowSkeleton = isEnabled;
        }

        private void OnCameraError(string errorMsg)
        {
            UpdateStatusText($"Error: {errorMsg}");
        }

        private void UpdateStatusText(string status)
        {
            if (statusText != null)
            {
                statusText.text = status;
            }
        }

        private void ResetDisplay()
        {
            if (detectedLetterText != null)
            {
                detectedLetterText.text = "-";
                detectedLetterText.color = unknownColor;
            }

            if (confidenceText != null)
            {
                confidenceText.text = "0%";
            }

            if (confidenceBar != null)
            {
                confidenceBar.fillAmount = 0f;
            }

            if (commitProgressBar != null)
            {
                commitProgressBar.fillAmount = 0f;
            }

            if (commitProgressText != null)
            {
                float targetSec = wordAssembler != null ? wordAssembler.CommitDwellTime : 5.0f;
                commitProgressText.text = $"Keep sign steady for {targetSec:F0}s to commit letter";
            }

            if (formedWordText != null)
            {
                formedWordText.text = (wordAssembler != null && !string.IsNullOrEmpty(wordAssembler.CurrentWord))
                    ? wordAssembler.CurrentWord : "-";
            }

            if (formedSentenceText != null)
            {
                formedSentenceText.text = (wordAssembler != null && !string.IsNullOrEmpty(wordAssembler.FullSentence))
                    ? $"Sentence: {wordAssembler.FullSentence}" : "Sentence: (empty)";
            }

            if (handednessText != null)
            {
                handednessText.text = "Hand: None";
            }
        }

        private void UpdateDebugReadout(HandTrackingData handData, ClassificationResult rawResult)
        {
            if (handData == null || handData.LandmarkCount < 21) return;

            Vector3 wrist = handData.GetLandmark(0);
            Vector3 indexTip = handData.GetLandmark(8);
            Vector3 thumbTip = handData.GetLandmark(4);

            debugCoordinatesText.text =
                $"Landmarks Detected: 21\n" +
                $"Wrist [0]: ({wrist.x:F2}, {wrist.y:F2}, {wrist.z:F2})\n" +
                $"Index Tip [8]: ({indexTip.x:F2}, {indexTip.y:F2}, {indexTip.z:F2})\n" +
                $"Thumb Tip [4]: ({thumbTip.x:F2}, {thumbTip.y:F2}, {thumbTip.z:F2})\n" +
                $"Raw Top-1: {rawResult.Letter} ({rawResult.Confidence * 100:F1}%)\n" +
                $"Latency: {rawResult.InferenceTimeMs:F2} ms";
        }

        private void OnDestroy()
        {
            if (mediaPipeManager != null)
            {
                mediaPipeManager.OnHandDataReceived -= OnHandDataReceived;
                mediaPipeManager.OnVideoFrameReceived -= OnVideoFrameReceived;
                mediaPipeManager.OnStatusChanged -= UpdateStatusText;
            }

            if (smoother != null)
            {
                smoother.OnStablePredictionChanged -= OnStablePredictionChanged;
            }

            if (webcamManager != null)
            {
                webcamManager.OnCameraError -= OnCameraError;
            }

            if (wordAssembler != null)
            {
                wordAssembler.OnWordUpdated -= OnWordUpdated;
                wordAssembler.OnDwellProgressUpdated -= OnDwellProgressUpdated;
                wordAssembler.OnLetterCommitted -= OnLetterCommitted;
            }
        }
    }
}
