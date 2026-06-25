This file is a merged representation of a subset of the codebase, containing specifically included files and files not matching ignore patterns, combined into a single document by Repomix.

# File Summary

## Purpose
This file contains a packed representation of a subset of the repository's contents that is considered the most important context.
It is designed to be easily consumable by AI systems for analysis, code review,
or other automated processes.

## File Format
The content is organized as follows:
1. This summary section
2. Repository information
3. Directory structure
4. Repository files (if enabled)
5. Multiple file entries, each consisting of:
  a. A header with the file path (## File: path/to/file)
  b. The full contents of the file in a code block

## Usage Guidelines
- This file should be treated as read-only. Any changes should be made to the
  original repository files, not this packed version.
- When processing this file, use the file path to distinguish
  between different files in the repository.
- Be aware that this file may contain sensitive information. Handle it with
  the same level of security as you would the original repository.

## Notes
- Some files may have been excluded based on .gitignore rules and Repomix's configuration
- Binary files are not included in this packed representation. Please refer to the Repository Structure section for a complete list of file paths, including binary files
- Only files matching these patterns are included: README.md, AudioApi/**/*.cs
- Files matching these patterns are excluded: bin/**, obj/**, packages/**, lib/**
- Files matching patterns in .gitignore are excluded
- Files matching default ignore patterns are excluded
- Files are sorted by Git change count (files with more changes are at the bottom)

# Directory Structure
```
AudioApi/Compents/FakeConnection.cs
AudioApi/Dummies/VoiceDummy.cs
AudioApi/EventArgs/Voice/PlayerBaseSpawnedEventArgs.cs
AudioApi/EventArgs/Voice/TrackFinishedEventArgs.cs
AudioApi/EventArgs/Voice/TrackLoadedEventArgs.cs
AudioApi/EventArgs/Voice/TrackSelectedEventArgs.cs
AudioApi/EventArgs/Voice/TrackSelectingEventArgs.cs
AudioApi/Extensions/MiscExtension.cs
AudioApi/Interfaces/IBuffer.cs
AudioApi/Interfaces/IEncoder.cs
AudioApi/Interfaces/ILogControl.cs
AudioApi/Interfaces/IPlaybackBuffer.cs
AudioApi/Interfaces/IPlayerBase.cs
AudioApi/Interfaces/IPlayerTarget.cs
AudioApi/Interfaces/IUnityMethod.cs
AudioApi/VoicePlayerBase.cs
README.md
```

# Files

## File: AudioApi/Compents/FakeConnection.cs
````csharp
using Mirror;
using System;

namespace AudioApi.Compents
{
    public class FakeConnection(int networkConnectionId) : NetworkConnectionToClient(networkConnectionId)
    {
        public override string address => "localhost";

        public override void Send(ArraySegment<byte> segment, int channelId = 0)
        {
        }
    }
}
````

## File: AudioApi/Dummies/VoiceDummy.cs
````csharp
using AudioApi.Compents;
using Mirror;
using System.Collections.Generic;
using UnityEngine;
using VoiceChat;

namespace AudioApi.Dummies
{ 
    /// <summary>
    /// 一个音乐假人生成器
    /// </summary>
    public static class VoiceDummy
    {
        /// <summary>
        /// 假人列表
        /// </summary>
        public static Dictionary<int, ReferenceHub> List { get; } = [];
        /// <summary>
        /// 清理全部假人
        /// </summary>
        /// <returns>若返回true 则成功清理所有假人</returns>
        public static bool Clear()
        {
            try
            {
                foreach (var player in List.Values)
                {
                    NetworkServer.RemovePlayerForConnection(player.connectionToClient,true);
                }
                List.Clear();
                return true;
            }
            catch { return false; }
        }
        /// <summary>
        /// 对单一玩家播放音乐
        /// <para><paramref name="player"/> 玩家的Hub</para>
        /// <para><paramref name="Id"/> 假人Id 若没有会创建他</para>
        /// <para><paramref name="file"/> 文件路径</para>
        /// <para><paramref name="Volume"/>音频大小 100为100% 默认为50f</para>
        /// <para><paramref name="Loop"/>是否循环 默认为false</para>
        /// </summary>
        /// <para><paramref name="player"/> 玩家的Hub</para>
        /// <param name="Id">假人Id 若没有会创建他</param>
        /// <param name ="file">文件路径</param>
        /// <param name="Volume">音频大小 100为100%</param>
        /// <param name="Loop">是否循环</param>
        public static void PlayToPlayer(this ReferenceHub player, int Id, string file, float Volume = 50f, bool Loop = false)
        {
            if (!List.ContainsKey(Id))
                Add(Id, "Bot");
            ReferenceHub component = List[Id];
            VoicePlayerBase VoicePlayerBase = VoicePlayerBase.Get(component);
            VoicePlayerBase.Enqueue(file, -1);
            VoicePlayerBase.LogDebug = false;
            VoicePlayerBase.BroadcastTo.Add(player);
            VoicePlayerBase.Volume = Volume;
            VoicePlayerBase.Loop = Loop;
            VoicePlayerBase.Play(0);
        }
        /// <summary>
        /// 向全体玩家播放音乐
        /// <para><paramref name="Id"/> 假人Id 若没有会创建他</para>
        /// <para><paramref name="file"/> 文件</para>
        /// <para><paramref name="Volume"/>音频大小 100为100% 默认为50f</para>
        /// <para><paramref name="Loop"/>是否循环 默认为false</para>
        /// </summary>
        /// <param name="Id">假人Id 若没有会创建他</param>
        /// <param name = "file">文件路径</param>
        /// <param name="Volume">音频大小 100为100%</param>
        /// <param name="Loop">是否循环</param>
        public static void Play(int Id, string file, float Volume = 50f, bool Loop = false)
        {
            if (!List.ContainsKey(Id))
                Add(Id, "Bot");
            ReferenceHub component = List[Id];
            VoicePlayerBase VoicePlayerBase = VoicePlayerBase.Get(component);
            VoicePlayerBase.Enqueue(file, -1);
            VoicePlayerBase.LogDebug = false;
            VoicePlayerBase.BroadcastChannel = VoiceChatChannel.Intercom;
            VoicePlayerBase.Volume = Volume;
            VoicePlayerBase.Loop = Loop;
            VoicePlayerBase.Play(0);
        }
        /// <summary>
        /// 停止播放音乐
        /// <para><paramref name="Id"/> 假人Id</para>
        /// </summary>
        /// <param name="Id">假人Id</param>
        public static void StopAudio(int Id)
        {
            try
            {
                VoicePlayerBase VoicePlayerBase = VoicePlayerBase.Get(List[Id]);
                if (VoicePlayerBase == null)
                    return;
                if (VoicePlayerBase.CurrentPlay != null)
                {
                    VoicePlayerBase.Stoptrack(true);
                    VoicePlayerBase.OnDestroy();
                }
            }
            catch 
            {
            
            }
        }
        /// <summary>
        /// 通过Id删除假人
        /// </summary>
        /// <param name="Id">假人Id</param>
        /// <returns>若返回true 则删除成功</returns>
        public static bool Remove(int Id)
        {
            if (List.TryGetValue(Id, out var hub))
            {
                if (hub.TryGetComponent<VoicePlayerBase>(out var voicePlayerBase))
                {
                    if (voicePlayerBase.CurrentPlay != null)
                    {
                        voicePlayerBase.Stoptrack(true);
                        voicePlayerBase.OnDestroy();
                    }
                }
                NetworkServer.RemovePlayerForConnection(hub.connectionToClient, true);
                List.Remove(Id);
                return true;
            }
            return false;
        }
        /// <summary>
        /// 向服务器添加一个假人
        /// <para>请注意! 该行为可能会导致玩家人数上限+1 请自觉添加人数定子!</para>
        /// <para><paramref name="Id"/> 假人Id</para>
        /// <para><paramref name="Name"/>假人昵称</para>
        /// </summary>
        /// <param name="Id">假人Id</param>
        /// <param name="Name">假人昵称</param>
        /// <returns>若返回为true 则说明成功添加假人</returns>
        public static bool Add(int Id, string Name = "Bot")
        {
            if (List.ContainsKey(Id))
                return false;
            GameObject obj = Object.Instantiate(NetworkManager.singleton.playerPrefab);
            NetworkServer.AddPlayerForConnection(new FakeConnection(Id), obj);
            ReferenceHub component = obj.GetComponent<ReferenceHub>();
            component.nicknameSync.Network_myNickSync = Name;
            List[Id] = component;
            return true;
        }
    }
}
````

## File: AudioApi/EventArgs/Voice/PlayerBaseSpawnedEventArgs.cs
````csharp
namespace AudioApi.EventArgs.Voice
{
    /// <summary>
    /// VoicePlayerBase生成
    /// </summary>
    public class PlayerBaseSpawnedEventArgs(VoicePlayerBase @base)
    {
        public VoicePlayerBase VoicePlayerBase { get; } = @base;
    }
}
````

## File: AudioApi/EventArgs/Voice/TrackFinishedEventArgs.cs
````csharp
namespace AudioApi.EventArgs.Voice
{
    /// <summary>
    /// 音频播放完毕
    /// </summary>
    public class TrackFinishedEventArgs
    {
        public VoicePlayerBase VoicePlayerBase { get; }
        public string Track { get; }
        public bool DirectPlay { get; }
        public TrackFinishedEventArgs(VoicePlayerBase playerBase, string track, bool directPlay)        {
            VoicePlayerBase = playerBase;
            Track = track;
            DirectPlay = directPlay;
        }
    }
}
````

## File: AudioApi/EventArgs/Voice/TrackLoadedEventArgs.cs
````csharp
namespace AudioApi.EventArgs.Voice
{
    /// <summary>
    /// 音频加载完成
    /// </summary>
    public class TrackLoadedEventArgs(VoicePlayerBase @base, string track, int queuePos, bool directPlay)
    {
        public VoicePlayerBase VoicePlayerBase { get; } = @base;
        public int QueuePos { get; } = queuePos;
        public string Track { get; } = track;
        public bool DirectPlay { get; } = directPlay;
    }
}
````

## File: AudioApi/EventArgs/Voice/TrackSelectedEventArgs.cs
````csharp
namespace AudioApi.EventArgs.Voice
{    /// <summary>
     /// 音频选择完成
     /// </summary>
    public class TrackSelectedEventArgs(VoicePlayerBase playerBase, bool directPlay, int queuePos)
    {
        public VoicePlayerBase VoicePlayerBase { get; } = playerBase;
        public bool DirectPlay { get; } = directPlay;
        public int QueuePos { get; } = queuePos;
    }
}
````

## File: AudioApi/EventArgs/Voice/TrackSelectingEventArgs.cs
````csharp
namespace AudioApi.EventArgs.Voice
{    /// <summary>
     /// 音频选择中
     /// </summary>
    public class TrackSelectingEventArgs
    {
        public VoicePlayerBase VoicePlayerBase { get; }
        public bool DirectPlay { get; }
        public bool IsAllowed { get; set; }
        public TrackSelectingEventArgs(VoicePlayerBase audioPlayerBase, bool directPlay, bool isAllowed)
        {
            VoicePlayerBase = audioPlayerBase;
            DirectPlay = directPlay;
            IsAllowed = isAllowed;
        }
    }
}
````

## File: AudioApi/Extensions/MiscExtension.cs
````csharp
using CentralAuth;

namespace AudioApi.Extensions
{
    /// <summary>
    /// 杂项扩展
    /// </summary>
    public static class MiscExtension
    {
        /// <summary>
        /// 检测玩家是否连接服务器 且玩家为真玩家
        /// </summary>
        /// <param name="hub">玩家Hub</param>
        public static bool IsConnected(this ReferenceHub hub)
        {
            return hub.authManager.InstanceMode == ClientInstanceMode.ReadyClient &&
                   hub.nicknameSync.NickSet &&
                   !hub.isLocalPlayer &&
                   !string.IsNullOrEmpty(hub.authManager.UserId) &&
                   !hub.authManager.UserId.Contains("Dummy");
        }
        /// <summary>
        /// 通过玩家ReferenceHub获取VoicePlayerBase
        /// </summary>
        /// <param name="hub">玩家的ReferenceHub</param>
        /// <param name="voicePlayerBase">VoicePlayerBase输出</param>
        /// <returns>如果为true，则说明能正常返回</returns>
        public static bool TryGetVoicePlayer(this ReferenceHub hub,out VoicePlayerBase? voicePlayerBase)
        {
            if(VoicePlayerBase.AudioPlayers.TryGetValue(hub, out var result))
            {
                voicePlayerBase = result;
                return true;
            }
            voicePlayerBase = null;
            return false;
        }
    }
}
````

## File: AudioApi/Interfaces/IBuffer.cs
````csharp
using NVorbis;
using System.Collections.Generic;

namespace AudioApi.Interfaces
{
    public interface IBuffer
    {
        /// <summary>
        /// 读取的Stream流
        /// </summary>
        Queue<float> StreamBuffer { get; }
        /// <summary>
        /// NVorbis提供的Reader
        /// </summary>
        public VorbisReader VorbisReader { get; set; }
        /// <summary>
        /// 发送的字节流
        /// </summary>
        float[] SendBuffer { get; set; }
        /// <summary>
        /// 读取的字节流
        /// </summary>
        float[] ReadBuffer { get; set; }
    }
}
````

## File: AudioApi/Interfaces/IEncoder.cs
````csharp
using VoiceChat.Codec;

namespace AudioApi.Interfaces
{    /// <summary>
     /// OpusEncoder接口，提供了OpusEncoder
     /// </summary>
    public interface IEncoder
    {
        /// <summary>
        /// Encoder，用于音频转译
        /// </summary>
        OpusEncoder Encoder { get; }
    }
}
````

## File: AudioApi/Interfaces/ILogControl.cs
````csharp
namespace AudioApi.Interfaces
{
    public interface ILogControl
    {
        /// <summary>
        /// Debug日志
        /// </summary>
        public bool LogDebug { get; set; }
        /// <summary>
        /// 消息日志
        /// </summary>
        public bool LogInfo { get; set; }
    }
}
````

## File: AudioApi/Interfaces/IPlaybackBuffer.cs
````csharp
using VoiceChat.Networking;

namespace AudioApi.Interfaces
{
    /// <summary>
    /// PlaybackBuffer接口，提供了PlaybackBuffer
    /// </summary>
    public interface IPlaybackBuffer
    {
        /// <summary>
        /// PlaybackBuffer，用于音频转换
        /// </summary>
        PlaybackBuffer PlaybackBuffer { get; }
    }
}
````

## File: AudioApi/Interfaces/IPlayerBase.cs
````csharp
using System.Collections.Generic;
using System.IO;
using VoiceChat;

namespace AudioApi.Interfaces
{
    /// <summary>
    /// PlayerBase接口，提供了大量的功能
    /// </summary>
    public interface IPlayerBase : IBuffer , IPlayerTarget, IEncoder, IPlaybackBuffer,ILogControl
    {       
        /// <summary>  
        /// 码率头，不建议自行修改    
        /// </summary>
        int HeadSamples { get; set; }
        /// <summary>
        /// 已经转译的流
        /// </summary>
        byte[] EncodedBuffer { get; }
        /// <summary>
        /// 包含音频的数据流
        /// </summary>
        MemoryStream CurrentPlayStream { get; set; }
        /// <summary>
        /// 正在播放的音乐路径
        /// </summary>
        string CurrentPlay { get; set; }
        /// <summary>
        /// 音频是否循环
        /// </summary>
        bool Loop { get; set; }
        /// <summary>
        /// 是否随机播放
        /// </summary>
        bool Shuffle { get; set; }
        /// <summary>
        /// 是否应在当前音频结束后继续切换播放
        /// </summary>
        bool Continue { get; set; }
        /// <summary>
        /// 是否播放音频
        /// </summary>
        bool ShouldPlay { get; set; }
        /// <summary>
        /// 所有播放的音乐
        /// </summary>
        List<string> AudioToPlay { get; set; }
        /// <summary>
        /// 音频大小 百分比
        /// </summary>
        float Volume { get; set; }
        /// <summary>
        /// 播放的类型，推荐Intercom
        /// </summary>
        VoiceChatChannel BroadcastChannel { get; set; }
        /// <summary>
        /// 音频是否播放完成
        /// </summary>
        bool IsFinished { get; set; }

        /// <summary>
        /// 播放后清理音频
        /// </summary>
        bool ClearOnFinish { get; set; }
        /// <summary>
        /// 播放音频
        /// </summary>
        /// <param name="queuePos">音频列表位置</param>
        void Play(int queuePos);
        /// <summary>
        /// 停止播放音频
        /// </summary>
        /// <param name="Clear">如果为true 下次播放从头播放</param>
        void Stoptrack(bool clear);
        /// <summary>
        /// 向列表加入音频
        /// </summary>
        /// <param name="audio">路径</param>
        /// <param name="pos">音频播放位置，使用-1转到队列末尾</param>
        void Enqueue(string audio, int pos);
        /// <summary>
        /// 音频处理核心
        /// </summary>
        /// <param name="position">播放坐标</param>
        /// <returns></returns>
        IEnumerator<float> Playback(int position);
    }
}
````

## File: AudioApi/Interfaces/IPlayerTarget.cs
````csharp
using System.Collections.Generic;
using System;

namespace AudioApi.Interfaces
{
    public interface IPlayerTarget
    {
        /// <summary>
        /// 所有接受播放的玩家Hub
        /// </summary>
        List<ReferenceHub> BroadcastTo { get; }
        /// <summary>
        /// 一个Func，符合该Func的玩家作为播放对象，为null则全部允许
        /// </summary>
        Func<ReferenceHub, bool> BroadcastFunc { get; }
    }
}
````

## File: AudioApi/Interfaces/IUnityMethod.cs
````csharp
namespace AudioApi.Interfaces
{
    public interface IUnityMethod
    {
        void OnDestroy();
        void Update();
        void Start();
        void Awake();
    }
}
````

## File: AudioApi/VoicePlayerBase.cs
````csharp
using MEC;
using Mirror;
using NVorbis;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using VoiceChat;
using VoiceChat.Codec;
using VoiceChat.Networking;
using Random = UnityEngine.Random;
using Log = LabApi.Features.Console.Logger;
using System;
using AudioApi.EventArgs.Voice;
using AudioApi.Interfaces;
using VoiceChat.Codec.Enums;
using AudioApi.Extensions;

namespace AudioApi
{
#pragma warning disable CS8618
    public class VoicePlayerBase : MonoBehaviour, IPlayerBase,IUnityMethod
    {
        /// <summary>
        /// AudioPlayers列表
        /// </summary>
        public static Dictionary<ReferenceHub, VoicePlayerBase> AudioPlayers { get; set; } = [];
        public OpusEncoder Encoder { get; } = new(OpusApplicationType.Voip);
        public PlaybackBuffer PlaybackBuffer { get; } = new PlaybackBuffer();
        public int HeadSamples { get; set; } = 1920;
        public byte[] EncodedBuffer { get; } = new byte[512];

        /// <summary>
        /// 玩家Hub
        /// </summary>
        public ReferenceHub Owner { get; set; }

        public bool stopTrack = false;
        public bool ready = false;
        public CoroutineHandle PlaybackCoroutine;
        public float allowedSamples;
        public int samplesPerSecond;
        public Queue<float> StreamBuffer { get; } = [];
        public VorbisReader VorbisReader { get; set; }
        public float[] SendBuffer { get; set; }
        public float[] ReadBuffer { get; set; }
        public float Volume { get; set; } = 100f;
        public List<string> AudioToPlay { get; set; } = [];
        public string CurrentPlay { get; set; }
        public MemoryStream CurrentPlayStream { get; set; }
        public bool Loop { get; set; } = false;
        public bool Shuffle { get; set; } = false;
        public bool Continue { get; set; } = true;
        public bool ShouldPlay { get; set; } = true;
        public bool LogDebug { get; set; } = false;
        public bool LogInfo { get; set; } = false;
        public bool IsFinished { get; set; } = false;
        public bool ClearOnFinish { get; set; } = false;
        public List<ReferenceHub> BroadcastTo { get; set; } = [];
        public Func<ReferenceHub,bool> BroadcastFunc { get; set; }
        public VoiceChatChannel BroadcastChannel { get; set; } = VoiceChatChannel.Proximity;

        /// <summary>
        /// 当音频选择中触发
        /// </summary>
        public static event Action<TrackSelectingEventArgs> OnTrackSelecting;
        /// <summary>
        /// 当音频选择完成触发
        /// </summary>
        public static event Action<TrackSelectedEventArgs> OnTrackSelected;
        /// <summary>
        /// 当音频加载完成触发
        /// </summary>
        public static event Action<TrackLoadedEventArgs> OnTrackLoaded;
        /// <summary>
        /// 当音频播放完成触发
        /// </summary>
        public static event Action<TrackFinishedEventArgs> OnFinishedTrack;
        /// <summary>
        /// 当生成触发
        /// </summary>
        public static event Action<PlayerBaseSpawnedEventArgs> OnSpawned;

        /// <summary>
        /// 创建VoicePlayerBase
        /// </summary>
        /// <param name="hub">游戏对象</param>
        /// <returns><see cref="VoicePlayerBase"/></returns>
        public static VoicePlayerBase Create()
        {
            var player = new GameObject().AddComponent<VoicePlayerBase>();
            AudioPlayers.Add(player.Owner, player);
            return player;
        }
        /// <summary>
        /// 通过Hub获取VoicePlayerBase
        /// </summary>
        /// <param name="hub">玩家Hub</param>
        /// <returns><see cref="VoicePlayerBase"/></returns>
        public static VoicePlayerBase Get(ReferenceHub hub)
        {
            if (AudioPlayers.TryGetValue(hub, out VoicePlayerBase player))
            {
                return player;
            }

            player = hub.gameObject.AddComponent<VoicePlayerBase>();
            player.Owner = hub;

            AudioPlayers.Add(hub, player);
            return player;
        }
        public virtual void Play(int queuePos)
        {
            if (PlaybackCoroutine.IsRunning)
                Timing.KillCoroutines(PlaybackCoroutine);
            PlaybackCoroutine = Timing.RunCoroutine(Playback(queuePos), Segment.FixedUpdate);
        }
        public virtual void Stoptrack(bool clear)
        {
            if (clear)
                AudioToPlay.Clear();
            stopTrack = true;
        }
        public virtual void Enqueue(string audio, int pos)
        {
            if (pos == -1)
                AudioToPlay.Add(audio);
            else
                AudioToPlay.Insert(pos, audio);
        }
        public virtual IEnumerator<float> Playback(int position)
        {
            stopTrack = false;
            IsFinished = false;
            int index = position;
            var trackselecting = new TrackSelectingEventArgs(this, index == -1, true);
            OnTrackSelecting?.Invoke(trackselecting);
            if(!trackselecting.IsAllowed)
            {
                if (AudioToPlay.Count >= 1)
                    Timing.RunCoroutine(Playback(0));
                yield break;
            }
            if (index != -1)
            {
                if (Shuffle)
                    AudioToPlay = [.. AudioToPlay.OrderBy(i => Random.value)];
                CurrentPlay = AudioToPlay[index];
                AudioToPlay.RemoveAt(index);
                if (Loop)
                {
                    AudioToPlay.Add(CurrentPlay);
                }
            }
            OnTrackSelected?.Invoke(new TrackSelectedEventArgs(this, index == -1, index));
            if (LogInfo)
                Log.Info($"加载音频中...");
            if (File.Exists(CurrentPlay))
            {
                if (!CurrentPlay.EndsWith(".ogg"))
                {
                    Log.Error($"音频 {CurrentPlay} 必须为.ogg格式");
                    yield return Timing.WaitForSeconds(1);
                    if (AudioToPlay.Count >= 1)
                        Timing.RunCoroutine(Playback(0));
                    yield break;
                }
                CurrentPlayStream = new MemoryStream(File.ReadAllBytes(CurrentPlay));
            }
            else
            {
                Log.Error($"音频 {CurrentPlay} 不存在，已经跳过");
                yield return Timing.WaitForSeconds(1);
                if (AudioToPlay.Count >= 1)
                    Timing.RunCoroutine(Playback(0));
                yield break;
            }
            CurrentPlayStream.Seek(0, SeekOrigin.Begin);
            VorbisReader = new VorbisReader(CurrentPlayStream);

            if (VorbisReader.Channels >= 2)
            {
                Log.Error($"音频 {CurrentPlay} 必须为单轨道");
                yield return Timing.WaitForSeconds(1);
                if (AudioToPlay.Count >= 1)
                    Timing.RunCoroutine(Playback(0));
                VorbisReader.Dispose();
                CurrentPlayStream.Dispose();
                yield break;
            }

            if (VorbisReader.SampleRate != 48000)
            {
                Log.Error($"音频 {CurrentPlay} 采样率必须为48000");
                yield return Timing.WaitForSeconds(1);
                if (AudioToPlay.Count >= 1)
                    Timing.RunCoroutine(Playback(0));
                VorbisReader.Dispose();
                CurrentPlayStream.Dispose();
                yield break;
            }
            OnTrackLoaded?.Invoke(new TrackLoadedEventArgs(this, CurrentPlay, index ,index == -1));

            if (LogInfo)
                Log.Info($"播放 {CurrentPlay}");

            samplesPerSecond = VoiceChatSettings.SampleRate * VoiceChatSettings.Channels;
            SendBuffer = new float[samplesPerSecond / 5 + HeadSamples];
            ReadBuffer = new float[samplesPerSecond / 5 + HeadSamples];
            int cnt;
            while ((cnt = VorbisReader.ReadSamples(ReadBuffer, 0, ReadBuffer.Length)) > 0)
            {
                if (stopTrack)
                {
                    VorbisReader.SeekTo(VorbisReader.TotalSamples - 1);
                    stopTrack = false;
                }
                while (!ShouldPlay)
                {
                    yield return Timing.WaitForOneFrame;
                }
                while (StreamBuffer.Count >= ReadBuffer.Length)
                {
                    ready = true;
                    yield return Timing.WaitForOneFrame;
                }
                for (int i = 0; i < ReadBuffer.Length; i++)
                {
                    StreamBuffer.Enqueue(ReadBuffer[i]);
                }
            }

            if (LogInfo)
                Log.Info($"播放完成");

            int nextQueuepos = 0;
            if (Continue && Loop && index == -1)
            {
                nextQueuepos = -1;
                Timing.RunCoroutine(Playback(nextQueuepos));
                OnFinishedTrack?.Invoke(new TrackFinishedEventArgs(this, CurrentPlay, index == -1));
                yield break;
            }

            if (Continue && AudioToPlay.Count >= 1)
            {
                IsFinished = true;
                Timing.RunCoroutine(Playback(nextQueuepos));
                OnFinishedTrack?.Invoke(new TrackFinishedEventArgs(this, CurrentPlay, index == -1));
                yield break;
            }

            IsFinished = true;
            OnFinishedTrack?.Invoke(new TrackFinishedEventArgs(this, CurrentPlay, index == -1));

            if (ClearOnFinish)
                Destroy(this);
        }
        public virtual void OnDestroy()
        {
            if (PlaybackCoroutine.IsRunning)
                Timing.KillCoroutines(PlaybackCoroutine);

            AudioPlayers.Remove(Owner);

            if (ClearOnFinish)
                NetworkServer.RemovePlayerForConnection(Owner.connectionToClient, true);
        }
        public virtual void Update()
        {
            if (Owner == null || !ready || StreamBuffer.Count == 0 || !ShouldPlay) return;

            allowedSamples += Time.deltaTime * samplesPerSecond;
            int toCopy = Mathf.Min(Mathf.FloorToInt(allowedSamples), StreamBuffer.Count);
            if (LogDebug)
                Log.Debug($"1 {toCopy} {allowedSamples} {samplesPerSecond} {StreamBuffer.Count} {PlaybackBuffer.Length} {PlaybackBuffer.WriteHead}");
            if (toCopy > 0)
            {
                for (int i = 0; i < toCopy; i++)
                {
                    PlaybackBuffer.Write(StreamBuffer.Dequeue() * (Volume / 100f));
                }
            }

            if (LogDebug)
                Log.Debug($"2 {toCopy} {allowedSamples} {samplesPerSecond} {StreamBuffer.Count} {PlaybackBuffer.Length} {PlaybackBuffer.WriteHead}");

            allowedSamples -= toCopy;

            while (PlaybackBuffer.Length >= 480)
            {
                PlaybackBuffer.ReadTo(SendBuffer, 480, 0L);
                int dataLen = Encoder.Encode(SendBuffer, EncodedBuffer, 480);

                foreach (var ply in ReferenceHub.AllHubs)
                {
                    var conn = ply.connectionToClient;
                    if (conn == null || !ply.IsConnected() || BroadcastTo.Count >= 1 && !BroadcastTo.Contains(ply)) continue;
                    if(BroadcastFunc != null)
                    {
                        if(BroadcastFunc.Invoke(ply))
                            conn.Send(new VoiceMessage(Owner, BroadcastChannel, EncodedBuffer, dataLen, false));
                    }
                    else
                        conn.Send(new VoiceMessage(Owner, BroadcastChannel, EncodedBuffer, dataLen, false));
                }
            }
        }
        public virtual void Start()
        {
            OnSpawned?.Invoke(new(this));
        }
        public virtual void Awake()
        {
        }
    }
}
````

## File: README.md
````markdown
# [中文]AudioAPI

这是一个SCP:SL的API库。

该API库向SCP:SL服务器添加了<b>玩家式播放音乐组件</b>与<b>音乐假人生成</b>，同时添加了更多事件以便开发者使用。

## 示例:

![示例图片](https://github.com/MengXinSheQu/AudioApi/blob/main/Image/Example.png)


## 安装:

从[Releases](https://github.com/MengXinSheQu/AudioApi/releases/latest)下载最新版本`AudioAPi.dll`，这个依赖不限制版本，你可以通过`EXILED`框架或`LabApi`框架使用(NWAPI除外)

## 使用:

注意: 这个并不是一个音乐播放插件，他更偏向于处理音频/假人添加。

这个API能让你的插件更快捷的播放音频，但是该播放受SCPSL的VoiceMessage限制(仅能播放48000采样率 单轨道ogg格式音频)。

## 处理:

你可以复制你想要的[音乐](https://www.bilibili.com/video/BV1ZLrhYtE69)，到[哔哩哔哩视频下载](https://snapany.com/zh/bilibili)下载视频，通过AdobeAU或其他软件转换为48000采样率的单轨道ogg格式音频。

## 开发小贴士:

你可以继承VoicePlayerBase，来制作其他的组件。

同时添加了以下四种事件，你可以通过事件更好的制作你的插件。

```
public static event Action<TrackSelectingEventArgs> OnTrackSelecting; //选择音频
public static event Action<TrackSelectedEventArgs> OnTrackSelected; //音频选择完成
public static event Action<TrackLoadedEventArgs> OnTrackLoaded; //音频加载
public static event Action<TrackFinishedEventArgs> OnFinishedTrack; //音频播放完成
```

# [English]AudioAPI

This is an API library for SCP:SL.

This API add <b>Voice Player Component</b> and <b>Music Dummy Spawner</b> to the SCP:SL server, as well as more events for developers to use.


## Example:

![Example Image](https://github.com/MengXinSheQu/AudioApi/blob/main/Image/Example.png)


## Download:

From [Releases](https://github.com/MengXinSheQu/AudioApi/releases/latest) download ```AudioAPi.dll```. This API does not limit the framework. You can use ```EXILED```or```LabApi```framework(Except NWAPI)

## Infomation:

Note: This is not a music player plugin. It prefers to handle audio/dummy additions.

This API allows your plugin to play audio faster. But this was limited by SCPSL's VoiceMessage(48000sample Mono .ogg)。

## Dev Tips:

These events at ```VoicePlayerBase```.

```
public static event Action<TrackSelectingEventArgs> OnTrackSelecting; //Selecting Music.
public static event Action<TrackSelectedEventArgs> OnTrackSelected; //Selected Music.
public static event Action<TrackLoadedEventArgs> OnTrackLoaded; //Load Music.
public static event Action<TrackFinishedEventArgs> OnFinishedTrack; //Finish play.
```
````
