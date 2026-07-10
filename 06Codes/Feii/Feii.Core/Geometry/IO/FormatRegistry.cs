using System;
using System.Collections.Generic;
using System.Linq;

namespace Feii.Core.Geometry.IO
{
    public class FormatRegistry : IFormatRegistry
    {
        private readonly Dictionary<string, IFormatReader> _readers = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IFormatWriter> _writers = new(StringComparer.OrdinalIgnoreCase);
        private IExchangeBridge? _exchangeBridge;

        public void RegisterReader(IFormatReader reader)
        {
            if (reader is null) return;
            _readers[reader.FormatExtension] = reader;
        }

        public void RegisterWriter(IFormatWriter writer)
        {
            if (writer is null) return;
            _writers[writer.FormatExtension] = writer;
        }

        public void SetExchangeBridge(IExchangeBridge bridge)
        {
            _exchangeBridge = bridge;
        }

        public IFormatReader? GetReader(string extension)
        {
            if (string.IsNullOrEmpty(extension)) return null;

            _readers.TryGetValue(extension, out var reader);
            if (reader is not null) return reader;

            if (_exchangeBridge is not null && _exchangeBridge.IsFormatSupported(extension))
            {
                return _exchangeBridge.CreateReader(extension);
            }

            return null;
        }

        public IFormatWriter? GetWriter(string extension)
        {
            if (string.IsNullOrEmpty(extension)) return null;
            _writers.TryGetValue(extension, out var writer);
            return writer;
        }

        public IReadOnlyList<string> GetSupportedFormats()
        {
            var formats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var key in _readers.Keys)
                formats.Add(key);
            foreach (var key in _writers.Keys)
                formats.Add(key);
            return formats.OrderBy(f => f).ToList();
        }
    }
}
