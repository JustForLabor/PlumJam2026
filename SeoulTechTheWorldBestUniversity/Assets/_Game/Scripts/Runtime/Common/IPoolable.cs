namespace Game.Common
{
    /// <summary>Called on checkout after activation, and before deactivation on return.
    /// Reset subscriptions, coroutines and transient state on return. Prewarming invokes neither hook.</summary>
    public interface IPoolable
    {
        void OnPoolGet();
        void OnPoolRelease();
    }
}
