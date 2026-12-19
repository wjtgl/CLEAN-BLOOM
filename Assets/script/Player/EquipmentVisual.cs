using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 상점 업그레이드 단계에 따라 오브젝트를 바꿔 보여 준다.
    /// levelObjects[0]=기본, [1]=1단계, [2]=2단계 중 현재 단계 하나만 켠다.
    /// 구매하는 순간(SaveSystem.OnChanged) 바로 바뀐다. 상점 미리보기에도 그대로 쓸 수 있다.
    /// </summary>
    public class EquipmentVisual : MonoBehaviour
    {
        public UpgradeType type;
        public GameObject[] levelObjects = new GameObject[3];

        [Tooltip("0 이상이면 저장값 대신 이 단계를 보여 줌(상점 미리보기용)")]
        public int previewLevel = -1;
        public int CurrentLevel { get; private set; }

        void OnEnable()
        {
            SaveSystem.OnChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            SaveSystem.OnChanged -= Refresh;
        }

        public void SetPreview(int level)
        {
            previewLevel = level;
            Refresh();
        }

        public void Refresh()
        {
            if (levelObjects == null || levelObjects.Length == 0) return;
            int lvl = previewLevel >= 0 ? previewLevel : ShopSystem.Level(type);
            CurrentLevel = Mathf.Clamp(lvl, 0, levelObjects.Length - 1);
            for (int i = 0; i < levelObjects.Length; i++)
                if (levelObjects[i] != null) levelObjects[i].SetActive(i == CurrentLevel);
        }
    }
}
