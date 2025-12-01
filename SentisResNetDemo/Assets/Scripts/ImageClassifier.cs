using UnityEngine;
using Unity.InferenceEngine;   // Inference Engine is the new version of Sentis, if you downloaded Sentis in the Package Manager, use -> using Unity.Sentis;

public class ImageClassifier : MonoBehaviour
{
    [Header("Model & Assets")]
    public ModelAsset modelAsset;   // drag the .onnx here
    public TextAsset labelsFile;    // drag the synset.txt here
    public Texture2D inputTexture;  // drag the .jpg here

    Model _runtimeModel;
    Worker _worker;
    string[] _labels;

    void Start()
    {
        // 1. Load the class labels (one label per line in the text file)
        _labels = labelsFile.text.Split('\n');

        // 2. Load the ONNX model into a runtime Model object
        _runtimeModel = ModelLoader.Load(modelAsset);

        // 3. Create a Worker (the inference engine) using the selected backend
        _worker = new Worker(_runtimeModel, BackendType.GPUCompute);

        // 4. Prepare an input tensor for a 224×224 RGB image (ResNet50 input size)
        var shape = new TensorShape(1, 3, 224, 224);
        using Tensor<float> inputTensor = new Tensor<float>(shape);

        // Convert the Texture2D into the tensor, resizing to 224×224 and filling RGB channels
        var transform = new TextureTransform().SetDimensions(224, 224, 3);
        TextureConverter.ToTensor(inputTexture, inputTensor, transform);

        // 5. Run the inference
        _worker.Schedule(inputTensor);

        // 6. Retrieve the model output (a 1×1000 vector of class scores)
        using Tensor<float> outputTensor = _worker.PeekOutput() as Tensor<float>;

        // Download the prediction scores from GPU/Compute backend to a CPU array
        float[] scores = outputTensor.DownloadToArray();

        // 7. Find the index with the highest score (top-1 prediction)
        int bestIndex = 0;
        float bestScore = scores[0];
        for (int i = 1; i < scores.Length; i++)
        {
            if (scores[i] > bestScore)
            {
                bestScore = scores[i];
                bestIndex = i;
            }
        }

        // Get label text safely (fallback if index is outside bounds)
        string rawLabel = bestIndex < _labels.Length
            ? _labels[bestIndex].Trim()
            : $"Class #{bestIndex}";

        // Print the predicted result to the Console
        Debug.Log($"[InferenceEngine] Predicted: {rawLabel}  (score={bestScore})");
    }

    void OnDestroy()
    {
        _worker?.Dispose();
    }
}
