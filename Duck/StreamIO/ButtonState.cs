using System.ComponentModel;

namespace StreamIO
{
    public class ButtonState : INotifyPropertyChanged
    {
        private bool mbPressed;

        public string Name { get; }
        public Color BackgroundColor => mbPressed ? Color.FromArgb("#16855C") : Color.FromArgb("#344256");

        public bool IsPressed
        {
            get => mbPressed;
            set
            {
                if (mbPressed == value)
                {
                    return;
                }
                mbPressed = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BackgroundColor)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public ButtonState(string name)
        {
            Name = name;
        }
    }
}

