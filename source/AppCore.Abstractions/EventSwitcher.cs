public class EventSwitcher
{
    private IEventSwithable _swithable { get; }
    private bool _listened = false;

    public EventSwitcher(IEventSwithable swithable)
    {
        _swithable = swithable;
    }

    public EventSwitcher(System.Action onListener, System.Action offListener)
    {
        _swithable = new DefaultSwitcher(onListener, offListener);
    }

    public void AddListeners()
    {
        if (_listened)
        {
            return;
        }

        _swithable.OnListener();
        _listened = true;
    }

    public void RemoveListeners()
    {
        if(_listened)
        {
            _swithable.OffListener();
        }
        _listened = false;
    }

    internal class DefaultSwitcher : IEventSwithable
    {
        private System.Action _onListener;
        private System.Action _offListener;
        public DefaultSwitcher(System.Action onListener, System.Action offListener)
        {
            this._onListener = onListener;
            this._offListener = offListener;
        }

        public void OffListener()
        {
            _offListener?.Invoke();
        }

        public void OnListener()
        {
            _onListener.Invoke();
        }
    }
}

