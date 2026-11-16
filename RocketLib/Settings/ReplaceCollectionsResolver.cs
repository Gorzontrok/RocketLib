using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Newtonsoft.Json.Serialization;

namespace RocketLib.Settings
{
    internal class ReplaceCollectionsResolver : DefaultContractResolver
    {
        internal static readonly ReplaceCollectionsResolver Instance = new ReplaceCollectionsResolver();

        protected override JsonArrayContract CreateArrayContract(Type objectType)
        {
            JsonArrayContract contract = base.CreateArrayContract(objectType);
            contract.OnDeserializingCallbacks.Add(Clear);
            return contract;
        }

        protected override JsonDictionaryContract CreateDictionaryContract(Type objectType)
        {
            JsonDictionaryContract contract = base.CreateDictionaryContract(objectType);
            contract.OnDeserializingCallbacks.Add(Clear);
            return contract;
        }

        // Json.NET raises this on the instance it is about to fill, one a constructor already filled included.
        private static void Clear(object collection, StreamingContext context)
        {
            try
            {
                IList list = collection as IList;
                if (list != null)
                {
                    if (!list.IsFixedSize && !list.IsReadOnly)
                    {
                        list.Clear();
                    }

                    return;
                }

                IDictionary dictionary = collection as IDictionary;
                if (dictionary != null)
                {
                    if (!dictionary.IsFixedSize && !dictionary.IsReadOnly)
                    {
                        dictionary.Clear();
                    }

                    return;
                }

                Type generic = collection.GetType().GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICollection<>));
                if (generic != null && !(bool)generic.GetProperty("IsReadOnly").GetValue(collection, null))
                {
                    generic.GetMethod("Clear").Invoke(collection, null);
                }
            }
            catch
            {
            }
        }
    }
}
