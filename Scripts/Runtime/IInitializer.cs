namespace Bipolar.SceneManagement
{
    public interface IInitializer
    {
        float InitializationProgress { get; }
        bool IsInitialized => InitializationProgress >= 0.999f;
    }
}
