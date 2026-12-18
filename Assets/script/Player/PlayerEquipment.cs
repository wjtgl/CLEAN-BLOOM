using System;
using System.Collections.Generic;
using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 봉투(쓰레기 ID 목록), 걸레 오염도, 물통 물 양. 용량은 상점 업그레이드 단계에서 가져온다.
    /// </summary>
    public class PlayerEquipment : MonoBehaviour
    {
        readonly List<string> bag = new List<string>();

        public int BagCount => bag.Count;
        public int MopDirt { get; private set; }
        public int Water { get; private set; }

        public int BagCapacity => ShopSystem.BagCapacity;
        public int MopCapacity => ShopSystem.MopCapacity;
        public int WaterCapacity => ShopSystem.WaterCapacity;
        public float SprayTime => ShopSystem.SprayTime;

        public bool BagFull => bag.Count >= BagCapacity;
        public bool MopFull => MopDirt >= MopCapacity;
        public bool WaterEmpty => Water <= 0;
        /// <summary>급수대에서 할 일이 있는지(걸레가 더럽거나 물이 덜 찼음).</summary>
        public bool NeedsService => MopDirt > 0 || Water < WaterCapacity;

        public event Action OnChanged;

        void Awake()
        {
            Water = WaterCapacity; // 분사기는 물이 가득 찬 상태로 시작
        }

        public void AddTrash(string id)
        {
            if (!bag.Contains(id)) bag.Add(id);
            OnChanged?.Invoke();
        }

        /// <summary>화로에서 봉투를 비운다. 담겨 있던 ID 목록을 돌려준다.</summary>
        public List<string> EmptyBag()
        {
            var ids = new List<string>(bag);
            bag.Clear();
            OnChanged?.Invoke();
            return ids;
        }

        public void AddMopDirt()
        {
            MopDirt = Mathf.Min(MopDirt + 1, MopCapacity);
            OnChanged?.Invoke();
        }

        public void UseWater()
        {
            Water = Mathf.Max(0, Water - 1);
            OnChanged?.Invoke();
        }

        /// <summary>급수대: 걸레 세척 + 물 보충을 한 번에.</summary>
        public void Service()
        {
            MopDirt = 0;
            Water = WaterCapacity;
            OnChanged?.Invoke();
        }
    }
}
