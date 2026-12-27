using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;

namespace Terra.Editor
{
    public static class SpeechFrames
    {
        // Precompute mouth opening so web playback needs no real-time PCM access.
        [MenuItem("Terra/Ada konuşma karelerini yenile")]
        public static void Bake()
        {
            const string folder = "Assets/_Terra/Resources/";
            var result = new StringBuilder();
            var files = Directory.GetFiles(folder+"Ses","*ada*.mp3");
            Array.Sort(files,StringComparer.Ordinal);
            foreach (string file in files)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(file.Replace('\\','/'));
                int stride = clip.frequency/10 * clip.channels;
                var data = new float[clip.samples * clip.channels];
                if (!clip.LoadAudioData() || !clip.GetData(data,0))
                    throw new InvalidOperationException(file);
                var levels = new float[(data.Length+stride-1)/stride];
                float peak=0;
                for(int i=0;i<levels.Length;i++)
                {
                    float sum=0;
                    for(int j=i*stride;j<Math.Min(data.Length,(i+1)*stride);j++) sum+=data[j]*data[j];
                    levels[i]=Mathf.Sqrt(sum/stride);
                    peak=Mathf.Max(peak,levels[i]);
                }
                if (peak<=0) throw new InvalidOperationException("Sessiz kayıt "+file);
                result.Append(clip.name).Append('=');
                foreach(float level in levels)
                    result.Append(level<peak*.095f ? '0' : level<peak*.44f ? '1' : '2');
                result.Append('\n');
            }
            File.WriteAllText(folder+"AdaMouth.txt",result.ToString(),new UTF8Encoding(false));
            AssetDatabase.ImportAsset(folder+"AdaMouth.txt",ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
