using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NotebookApp
{
    /// <summary>
    /// Task data model (associated with a specific date)
    /// </summary>
    public class TaskItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private Guid _id = Guid.NewGuid();
        private string _content = string.Empty;
        private string _taskCycle = string.Empty;
        private string _taskCategory = string.Empty;
        private bool _isCompleted;
        private DateTime _taskDate = DateTime.Today;

        // Unique identifier
        public Guid Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        // Task content
        public string Content
        {
            get => _content;
            set { _content = value; OnPropertyChanged(); }
        }

        // Task cycle (Daily/Weekly)
        public string TaskCycle
        {
            get => _taskCycle;
            set { _taskCycle = value; OnPropertyChanged(); }
        }

        // Task category (Shopping/Work)
        public string TaskCategory
        {
            get => _taskCategory;
            set { _taskCategory = value; OnPropertyChanged(); }
        }

        // Task completion status
        public bool IsCompleted
        {
            get => _isCompleted;
            set
            {
                if (_isCompleted != value)
                {
                    _isCompleted = value;
                    OnPropertyChanged();
                }
            }
        }

        // Task associated date (linked to a specific day)
        public DateTime TaskDate
        {
            get => _taskDate;
            set { _taskDate = value; OnPropertyChanged(); }
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
