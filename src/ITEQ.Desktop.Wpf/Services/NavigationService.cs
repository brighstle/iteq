using System;
using System.Collections.Generic;

namespace ITEQ.Desktop.Wpf.Services
{
    public class NavigationService
    {
        private readonly Stack<object> _backStack = new();
        private readonly Stack<object> _forwardStack = new();
        public object? CurrentView { get; private set; }
        private readonly Dictionary<string, Type> _viewRegistry = new();

        public void Register(string key, Type viewModelType)
        {
            _viewRegistry[key] = viewModelType;
        }

        public void Navigate(string key)
        {
            if (_viewRegistry.TryGetValue(key, out var type))
            {
                var instance = Activator.CreateInstance(type);
                NavigateTo(instance);
            }
            else
            {
                throw new ArgumentException($"View key '{key}' not registered.");
            }
        }

        public void NavigateTo(object view)
        {
            if (CurrentView != null)
                _backStack.Push(CurrentView);
            CurrentView = view;
            _forwardStack.Clear();
        }

        public void GoBack()
        {
            if (_backStack.Count > 0)
            {
                _forwardStack.Push(CurrentView!);
                CurrentView = _backStack.Pop();
            }
        }

        public void GoForward()
        {
            if (_forwardStack.Count > 0)
            {
                _backStack.Push(CurrentView!);
                CurrentView = _forwardStack.Pop();
            }
        }
    }
}