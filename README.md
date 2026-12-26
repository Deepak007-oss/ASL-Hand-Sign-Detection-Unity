# ASL Hand Sign Detection — Unity + MediaPipe

A Windows-focused prototype for recognizing American Sign Language (ASL) fingerspelled alphabet gestures using a webcam, MediaPipe Hands, Python, and Unity. The Python bridge detects a hand and sends its landmark data to the Unity application, where the project processes predictions and displays them in its interface.

> **Project status:** The project has been opened in Unity and the user has confirmed that the camera and MediaPipe recognition flow works on their computer. This is not a claim that every letter has been independently accuracy-tested on different users or devices. Please see **Testing and limitations** below.

## Contents

- [Features in this repository](#features-in-this-repository)
- [How it works](#how-it-works)
- [Technology stack](#technology-stack)
- [Repository structure](#repository-structure)
- [Requirements](#requirements)
- [Setup on Windows](#setup-on-windows)
- [Run the project](#run-the-project)
- [Word formation and speech](#word-formation-and-speech)
- [Training and exporting the model](#training-and-exporting-the-model)
- [Testing and limitations](#testing-and-limitations)
- [Troubleshooting](#troubleshooting)
- [Dataset and acknowledgements](#dataset-and-acknowledgements)
- [Contributing](#contributing)
- [License](#license)

## Features in this repository

The source code includes the following functionality:

- Webcam capture using OpenCV in the Python bridge.
- Hand tracking using MediaPipe Hands, configured to process one hand.
- Extraction and transmission of 21 hand landmarks (x, y, z) to Unity over local UDP (default port `5052`).
- Unity-side landmark processing and a C# classifier using exported model weights.
- Prediction smoothing and confidence filtering.
- J and Z fingertip-trajectory handling in the classifier code.
- A Unity UI for camera status and prediction display, with a hand skeleton renderer.
- Word assembly with a configurable 5-second default dwell time for committing a stable letter.
- Automatic word spacing after a configurable hand-absence interval (2.5 seconds by default).
- Windows text-to-speech through Windows SAPI, when enabled and available.
- Keyboard-based offline letter simulation in the Unity Editor/application.

The repository also contains a PyTorch checkpoint and an ONNX export. **The current Unity classifier uses the JSON weights in `Assets/StreamingAssets`; an ONNX Runtime inference integration is not configured in this project.**

## How it works

```text
Laptop webcam
    |
    v
Python bridge (OpenCV + MediaPipe Hands)
    |
    | 21 hand landmarks + video data over local UDP
    | default UDP port: 5052
    v
Unity application
    |
    v
Landmark processing and C# classification
    |
    v
Prediction smoothing / confidence filtering
    |
    v
Unity display and word assembly
    |
    v
Optional Windows text-to-speech
```

## Technology stack

| Component | Technology |
|---|---|
| Application and interface | Unity 6, C# |
| Hand tracking | MediaPipe Hands |
| Webcam and image processing | Python, OpenCV |
| Model training | PyTorch, scikit-learn, pandas, NumPy |
| Unity classifier weights | JSON weights in `Assets/StreamingAssets` |
| Model export artifact | ONNX |
| Unity/Python communication | Local UDP |
| Speech output | Windows SAPI (PowerShell/COM) |

## Repository structure

```text
ASL-Hand-Sign-Detection-Unity/
├── Assets/
│   ├── Models/                 # Exported ONNX model files
│   ├── Scenes/                 # MainScene.unity
│   ├── Scripts/                # Unity C# scripts
│   └── StreamingAssets/        # Classifier JSON weights and landmark data
├── Packages/                   # Unity package manifest and lock file
├── ProjectSettings/            # Unity project settings
├── python/
│   ├── data/                   # Landmark samples and labels
│   ├── models/                 # PyTorch model checkpoint
│   ├── mediapipe_bridge.py     # Webcam + MediaPipe + UDP bridge
│   ├── train_model.py         # Model training
│   ├── evaluate_model.py      # Evaluation script
│   ├── export_model.py        # Export model artifacts
│   ├── extract_landmarks.py   # Landmark extraction utility
│   ├── dataset_pipeline.py    # Dataset preparation pipeline
│   └── requirements.txt       # Python dependencies
├── setup_python.bat            # Creates the Python 3.11 environment
├── run_mediapipe_bridge.bat    # Starts the Python bridge manually
├── train_and_export.bat        # Trains and exports the model
└── README.md
```

## Requirements

### Software

- Windows 10 or Windows 11.
- Python **3.11, 64-bit**. The bridge uses the `mp.solutions.hands` API and is configured for Python 3.11; do not use Python 3.14 for this project environment.
- Unity Editor **6000.6.4f1** (Unity 6.6.4f1), as recorded in `ProjectSettings/ProjectVersion.txt`.
- Unity Hub.
- A working webcam.

### Hardware

A webcam and a computer capable of running the selected Unity Editor and Python/OpenCV/MediaPipe are required. Performance depends on the computer, camera, lighting, and Unity settings. No dedicated depth camera or Kinect device is required.

## Setup on Windows

### 1. Install Python 3.11

1. Download and install 64-bit Python 3.11 from [python.org](https://www.python.org/downloads/).
2. During installation, enable **Add Python to PATH** if that option is offered.
3. Open Command Prompt or PowerShell and check:

   ```powershell
   py -3.11 --version
   ```

   The command should report Python 3.11.x.

### 2. Create the project Python environment

1. Extract or clone this repository.
2. Open the project root folder (the folder containing `setup_python.bat`).
3. Double-click `setup_python.bat`.
4. Wait for the script to create `.venv` and install `python/requirements.txt`.
5. Confirm that the script reports that the Python environment is ready.

The setup script uses the Python 3.11 launcher (`py -3.11`) and installs dependencies into the project's local `.venv` folder. You do not need to install `freenect`; this project uses a regular webcam rather than a Kinect device.

### 3. Open the Unity project

1. Open Unity Hub.
2. Choose **Add** / **Add project from disk**.
3. Select the repository's root folder (the folder containing `Assets`, `Packages`, and `ProjectSettings`).
4. Open the project with Unity `6000.6.4f1` where available. Opening it with another Editor version may trigger an upgrade; make a backup before accepting project upgrades.
5. Open `Assets/Scenes/MainScene.unity` from the Project window if it is not already open.

If the scene or UI is not present as expected, check the Unity Console for compilation or scene setup errors before proceeding.

## Run the project

### Automatic mode

1. Complete the Python setup above.
2. Open the Unity project and `Assets/Scenes/MainScene.unity`.
3. Press **Play** in the Unity Editor.
4. Click **START CAMERA** in the project UI.
5. Allow camera access if Windows prompts you.
6. Hold a hand in view of the webcam and observe the Unity prediction display.

The Unity `MediaPipeManager` is configured to start `python/mediapipe_bridge.py` automatically and listen for UDP data on port `5052`.

### Manual bridge mode

If automatic startup does not work, use the manual mode to see Python output:

1. Run `run_mediapipe_bridge.bat` from the repository root.
2. Confirm that the Python bridge opens the webcam.
3. Open the Unity scene, press **Play**, and click **START CAMERA**.
4. Check the Unity Console and the Python terminal if no landmarks arrive.

Only one application should own the webcam at a time. Close other camera applications (such as video meeting software) before testing.

## Word formation and speech

The Unity `WordAssembler` source includes these controls and defaults:

- A stable candidate letter is committed after a **5-second default dwell time** (configurable in the Inspector).
- A pause with no detected hand automatically inserts a space after **2.5 seconds by default** (configurable).
- `Space`: insert a space / finish the current word.
- `Backspace`: delete the last character.
- `Delete`: clear the current word.
- `Enter`: speak the assembled text, when speech output is enabled.
- The **SPEAK** UI control invokes Windows text-to-speech through Windows SAPI.

The automatic speak-on-hand-rest option is disabled by default in the supplied script. Actual UI behavior can also depend on the scene's serialized component settings.

## Training and exporting the model

The repository includes the training data files, training script, PyTorch checkpoint, ONNX export, and Unity JSON weights.

To retrain and export:

1. Complete Python setup first.
2. From the project root, run `train_and_export.bat`.
3. The batch file runs the training, export, and evaluation scripts in sequence.
4. Review the console output and generated files before committing changes.

The training script uses a stratified 80/20 train/test split with a fixed random seed, Adam optimization, a StepLR scheduler, and cross-entropy loss. The evaluation script reports metrics for the supplied data split. Report measured results from a fresh run rather than copying an unverified accuracy figure into a project report.

## Testing and limitations

- The repository owner has confirmed that the webcam/MediaPipe-to-Unity flow starts and produces recognition on their computer.
- The project contains a classifier intended for the 26 letters A–Z. Test every letter with multiple attempts before claiming complete alphabet accuracy.
- ASL fingerspelling includes static and motion-based letters; J and Z require movement, so test their trajectories separately.
- Recognition can vary with camera angle, distance, lighting, hand orientation, and individual signing style.
- This project recognizes fingerspelled alphabet gestures; it is **not a complete translation system for all ASL grammar, vocabulary, facial expressions, or two-handed signs**.
- No independently verified cross-user accuracy, latency, or frame-rate benchmark is claimed here.

## Troubleshooting

### Python 3.11 is not found

- Install 64-bit Python 3.11.
- Reopen the terminal after installation.
- Check `py -3.11 --version` and rerun `setup_python.bat`.

### `ModuleNotFoundError` for MediaPipe or OpenCV

- Run `setup_python.bat` from the repository root.
- Confirm that `.venv\Scripts\python.exe` exists.
- Avoid launching the bridge with a different global Python installation.

### Camera does not open

- Close other applications using the webcam.
- Check Windows **Settings → Privacy & security → Camera** and enable camera access for desktop apps.
- Try the manual bridge mode to inspect Python's error output.

### Unity receives no MediaPipe data

- Confirm that the Python bridge is running.
- Confirm Unity's listener and the Python bridge use the same UDP port (`5052` by default).
- Check whether firewall/security software is blocking local UDP communication.
- Inspect the Unity Console for UDP bind errors or Python process startup errors.

### Unity scene opens blank or without the project interface

- In the Project window, open `Assets/Scenes/MainScene.unity`.
- Check the Hierarchy and Console windows.
- If the scene needs to be regenerated, inspect the available **ASL Detection** editor menu and follow any setup instructions in the Unity Console. Save a backup before making scene changes.

## Dataset and acknowledgements

The repository contains landmark data and references these upstream resources in the project materials:

- [Kaggle ASL Alphabet dataset](https://www.kaggle.com/datasets/grassknoted/asl-alphabet)
- [MediaPipe hand gesture recognition reference repository](https://github.com/kinivi/hand-gesture-recognition-using-mediapipe)
- [MediaPipe](https://developers.google.com/mediapipe)
- [Unity](https://unity.com/)

Please review and comply with the terms and licenses of each upstream dataset, library, and reference project before redistributing their contents. The presence of a dataset or model file in this repository does not imply that it is unrestricted for reuse.

## Contributing

Issues and pull requests are welcome. When reporting a bug, include your Windows version, Unity Editor version, Python version, relevant Unity Console output, and the Python bridge terminal output. Do not include personal file paths, private data, or webcam recordings without consent.

## License

No repository-wide license is currently provided. Unless a license is added, the code is not automatically granted an open-source reuse license. Upstream datasets and dependencies remain subject to their own terms.
