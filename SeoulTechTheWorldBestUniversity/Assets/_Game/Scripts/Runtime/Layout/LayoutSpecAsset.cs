using System;
using UnityEngine;

namespace Game.Layout
{
    /// <summary>레이아웃 설정 SO. ToSpec()은 매번 새 복사본을 만든다(플레이 중 값 변경은 복사본에만).</summary>
    [CreateAssetMenu(menuName = "Game/Layout/LayoutSpec", fileName = "LayoutSpec")]
    public sealed class LayoutSpecAsset : ScriptableObject
    {
        [Serializable]
        private struct RegionRuleData
        {
            [Tooltip("열 높이 대비 비율")] public float heightRatio;
            [Tooltip("기준 폭(referenceWidth) 열에서의 최소 높이(px)")] public float minRef;
            [Tooltip("기준 폭(referenceWidth) 열에서의 최대 높이(px)")] public float maxRef;

            public RegionRuleData(float heightRatio, float minRef, float maxRef)
            {
                this.heightRatio = heightRatio;
                this.minRef = minRef;
                this.maxRef = maxRef;
            }

            public RegionRule ToRule() => new RegionRule(heightRatio, minRef, maxRef);
        }

        [Header("열")]
        [Tooltip("열 최대 가로/세로 비. 0.625 = 10:16 (태블릿 좌우 여백)")]
        [SerializeField] private float maxColumnAspect = 0.625f;
        [Tooltip("UI 배율·최소/최대 높이의 기준 열 너비(px)")]
        [SerializeField] private float referenceWidth = 1080f;
        [Tooltip("열의 월드 너비(유닛). 카메라가 이 폭을 기기와 무관하게 고정")]
        [SerializeField] private float columnWorldWidth = 9f;

        [Header("고정 높이 영역 (열 높이 비율, 최소 기준px, 최대 기준px)")]
        [SerializeField] private RegionRuleData hud = new RegionRuleData(0.07f, 120f, 180f);
        [SerializeField] private RegionRuleData turretLine = new RegionRuleData(0.09f, 160f, 240f);
        [SerializeField] private RegionRuleData actionBar = new RegionRuleData(0.09f, 150f, 220f);

        [Header("그리드 · 전장")]
        [Tooltip("Grid 한 변 = min(열 너비 × gridWidthRatio, 열 높이 × gridMaxHeightRatio)")]
        [SerializeField] private float gridWidthRatio = 0.92f;
        [SerializeField] private float gridMaxHeightRatio = 0.40f;
        [Tooltip("전장이 부족할 때 Grid를 줄일 수 있는 하한(열 너비 비)")]
        [SerializeField] private float gridMinWidthRatio = 0.60f;
        [Tooltip("전장 높이 하한(열 높이 비)")]
        [SerializeField] private float battlefieldMinHeightRatio = 0.30f;

        [Header("포대")]
        [Tooltip("TurretLine 안 포대 기준점(정규화, 0,0 = 좌하단)")]
        [SerializeField] private Vector2 turretAnchor = new Vector2(0.5f, 0.35f);

        /// <summary>Logic 설정 복사본. 검증은 하지 않는다(LayoutSolver.Solve가 Validate 호출).</summary>
        public LayoutSpec ToSpec()
        {
            return new LayoutSpec
            {
                MaxColumnAspect = maxColumnAspect,
                ReferenceWidth = referenceWidth,
                ColumnWorldWidth = columnWorldWidth,
                Hud = hud.ToRule(),
                TurretLine = turretLine.ToRule(),
                ActionBar = actionBar.ToRule(),
                GridWidthRatio = gridWidthRatio,
                GridMaxHeightRatio = gridMaxHeightRatio,
                GridMinWidthRatio = gridMinWidthRatio,
                BattlefieldMinHeightRatio = battlefieldMinHeightRatio,
                TurretAnchorX = turretAnchor.x,
                TurretAnchorY = turretAnchor.y
            };
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // 인스펙터 입력 경계: 잘못된 값을 바로 알린다.
            try
            {
                ToSpec().Validate();
            }
            catch (ArgumentException e)
            {
                Debug.LogException(e, this);
            }
        }
#endif
    }
}
