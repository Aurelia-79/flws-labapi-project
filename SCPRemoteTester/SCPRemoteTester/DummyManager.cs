using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Mirror;
using PlayerRoles;
using UnityEngine;

namespace SCPRemoteTester
{
    public sealed class DummyManager
    {
        private readonly Dictionary<int, ReferenceHub> _dummies = new();
        private int _nextId = 9000;

        private TesterController _controller;

        public int Count => _dummies.Count;

        public void SetController(TesterController ctrl) => _controller = ctrl;

        public IReadOnlyList<(int Id, ReferenceHub Hub, string Nickname, string Role)> GetAll()
        {
            var list = new List<(int, ReferenceHub, string, string)>();
            foreach (var kv in _dummies)
            {
                var hub = kv.Value;
                if (hub == null) continue;
                list.Add((kv.Key, hub, hub.nicknameSync.MyNick, hub.GetRoleId().ToString()));
            }
            return list;
        }

        public ReferenceHub Get(int id)
        {
            _dummies.TryGetValue(id, out var hub);
            return hub;
        }

        /// <summary>
        /// 在主线程上生成假人，当前线程等待结果。
        /// </summary>
        public (List<int> Ids, string Error) Spawn(int count, RoleTypeId role, string namePrefix)
        {
            if (_controller == null)
                return (new List<int>(), "TesterController 未初始化");

            var result = new List<int>();
            string error = null;
            var done = new ManualResetEventSlim(false);

            _controller.Enqueue(() =>
            {
                try
                {
                    var netManager = NetworkManager.singleton;
                    if (netManager == null) { error = "NetworkManager.singleton 为空"; return; }

                    var prefab = netManager.playerPrefab;
                    if (prefab == null) { error = "playerPrefab 为空"; return; }

                    for (int i = 0; i < count; i++)
                    {
                        int id = _nextId++;
                        var obj = UnityEngine.Object.Instantiate(prefab);
                        if (obj == null) { _nextId--; continue; }

                        var conn = new FakeConnection(id);
                        NetworkServer.AddPlayerForConnection(conn, obj);
                        var hub = obj.GetComponent<ReferenceHub>();
                        if (hub == null) { _nextId--; continue; }

                        hub.nicknameSync.Network_myNickSync = $"{namePrefix}_{id}";
                        hub.roleManager.ServerSetRole(role, RoleChangeReason.RemoteAdmin);
                        _dummies[id] = hub;
                        result.Add(id);
                    }

                    error = null;
                }
                catch (Exception ex)
                {
                    error = $"{ex.GetType().Name}: {ex.Message}";
                }
                finally
                {
                    done.Set();
                }
            });

            done.Wait(TimeSpan.FromSeconds(10));
            return (result, error);
        }

        public bool Despawn(int id)
        {
            if (!_dummies.TryGetValue(id, out var hub)) return false;
            if (hub != null)
            {
                NetworkServer.RemovePlayerForConnection(hub.connectionToClient, true);
                UnityEngine.Object.Destroy(hub.gameObject);
            }
            _dummies.Remove(id);
            return true;
        }

        public void DespawnAll()
        {
            foreach (var id in _dummies.Keys.ToList())
                Despawn(id);
        }
    }
}
