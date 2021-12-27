using System.Collections;
using System.Collections.Generic;

namespace Auto_Clicker_GUI.Data
{
    internal class InputList : IList<InputData>
    {
        private List<InputData> list = new();

        public InputData this[int index]
        {
            get => list[index];

            set => list[index] = value;
        }

        public int Count => list.Count;

        public bool IsReadOnly => false;

        public void Add(InputData item)
        {
            list.Add(item);
        }

        public void Clear()
        {
            list.Clear();
        }

        public bool Contains(InputData item)
        {
            return list.Contains(item);
        }

        public void CopyTo(InputData[] array, int arrayIndex)
        {
            list.CopyTo(array, arrayIndex);
        }

        public IEnumerator<InputData> GetEnumerator()
        {
            return list.GetEnumerator();
        }

        public int IndexOf(InputData item)
        {
            return list.IndexOf(item);
        }

        public void Insert(int index, InputData item)
        {
            list.Insert(index, item);
        }

        public bool Remove(InputData item)
        {
            return list.Remove(item);
        }

        public void RemoveAt(int index)
        {
            list.RemoveAt(index);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return list.GetEnumerator();
        }

        /// <summary>
        /// Swap the places of 2 items in the list
        /// </summary>
        /// <param name="firstIndex">First item's index</param>
        /// <param name="secondIndex">Second item's index</param>
        public void Swap(int firstIndex, int secondIndex)
        {
            InputData oldValue = list[firstIndex];

            list[firstIndex] = list[secondIndex];

            list[secondIndex] = oldValue;
        }
    }
}