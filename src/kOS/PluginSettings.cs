using System;
using System.Xml;
using KSP.IO;

namespace kOS
{
    internal static class PluginSettings
    {
        // kOS modules share one PluginData file. Keep the normal KSP loader for
        // valid files, including all saved settings and opt-in permissions.
        internal static PluginConfiguration Load<T>()
        {
            var config = PluginConfiguration.CreateForType<T>();
            try
            {
                config.load();
                return config;
            }
            catch (XmlException)
            {
                // An interrupted write can leave an empty, truncated or zero-filled
                // document. Preserve it before letting KSP create clean defaults.
                // Propagate I/O errors rather than overwriting inaccessible settings.
                string path = IOUtils.GetFilePathFor(typeof(T), "config.xml");
                string backup = path + ".invalid-" + Guid.NewGuid().ToString("N") + ".bak";
                System.IO.File.Move(path, backup);
                UnityEngine.Debug.LogWarning("kOS: Invalid settings backed up to " + backup);
                var defaults = PluginConfiguration.CreateForType<T>();
                defaults.save();
                return defaults;
            }
        }
    }
}
