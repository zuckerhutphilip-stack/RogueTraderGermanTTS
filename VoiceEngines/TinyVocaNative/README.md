# TinyVoca – native DLL

RTTinyVoca.dll uses the existing LibTorch CPU runtime and German eSpeak frontend. Build with build.cmd pointing to the directory containing torchcpu and an output directory. The mod uses the DLL when present and retains the original worker for older installations.

The test package was built using --native-tiny PATH_TO_RTTinyVoca.dll together with the Blue and Reverb options. It omits TinyVoca.exe. tiny6.pt and the LibTorch DLLs remain required.

Tests outside Unity generated finite, non-silent audio for all 73 available speaker IDs at emotion 0. Eight emotion values for speaker 0 matched the original sample counts. Repeated original and native runs had waveform correlations above 0.999 in the tested cases. Sampling can vary between runs. In-game stability, cancellation and memory behavior remain unverified.

The model remains a TorchScript ZIP container. A portable ONNX export or a native reimplementation of the model graph has not been validated. Renaming or splitting the archive would not establish Nexus acceptance.
