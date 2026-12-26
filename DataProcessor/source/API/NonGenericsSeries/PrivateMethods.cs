using DataProcessor.source.Core.ValueStorage;
using DataProcessor.source.EngineWrapper.SortingEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataProcessor.source.API.NonGenericsSeries
{
    // this partial class contains private methods for the Series class (non-generic version)
    public partial class Series
    {
        private Series SortValueTyped<T>(
            T[] nonNullValues,
            bool ascending,
            bool nullsFirst)
        {
            var listedIndex = this.index.ToList();
            var nullPositionsList = this.valueStorage.NullIndices.ToList();
            var nullPositionsSet = new HashSet<int>(nullPositionsList);
            int nullCount = this.valueStorage.NullIndices.Count();
            // Lọc ra các index không nằm ở vị trí mà phần tử đó là null
            List<object> nonNullIndex = new List<object>();
            for(int i = 0; i < this.index.Count(); i++)
            {
                if (!nullPositionsSet.Contains(i))
                {
                    nonNullIndex.Add(this.index.GetIndex(i));

                }
            }
            IndexValueSorter.SortByValue(
                nonNullValues,
                nonNullIndex,
                ascending);

            // After sorting concatenate the value and index to get the result
            List<object?> values = new();
            List<object> index = new();
            

            if (nullsFirst)
            {
                for (int i = 0; i < nullCount; i++)
                {
                    values.Add(null);
                    index.Add(listedIndex[nullPositionsList[i]]);
                }
                    
            }
            values.AddRange(nonNullValues.Cast<object?>());
            index.AddRange(nonNullIndex);

            if (!nullsFirst)
            {
                for (int i = 0; i < nullCount; i++)
                {
                    values.Add(null);
                    index.Add(listedIndex[nullPositionsList[i]]);
                }
            }
            if(index.Count > 0)
            {
                var ti = true;
            }
            return new Series(
                values,
                index,
                dataType,
                seriesName);
        }
    }
}

