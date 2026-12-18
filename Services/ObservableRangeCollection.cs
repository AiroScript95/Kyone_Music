using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace KyoneMusic.Services
{
    public sealed class ObservableRangeCollection<T> : ObservableCollection<T>
    {
        public void SubstituirTudo(IEnumerable<T> itens)
        {
            List<T> novosItens = itens.ToList();

            CheckReentrancy();
            Items.Clear();

            foreach (T item in novosItens)
                Items.Add(item);

            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }
}