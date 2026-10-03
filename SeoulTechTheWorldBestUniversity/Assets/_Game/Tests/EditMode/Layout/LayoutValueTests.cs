using System;
using Game.Layout;
using NUnit.Framework;

namespace Game.Tests.LayoutTests
{
    public class RectFTests
    {
        [Test]
        public void Contains_PointOnEdge_ReturnsTrue()
        {
            var rect = new RectF(10f, 20f, 100f, 50f);

            Assert.That(rect.Contains(10f, 20f), Is.True);
            Assert.That(rect.Contains(110f, 70f), Is.True);
        }

        [Test]
        public void Contains_PointOutside_ReturnsFalse()
        {
            var rect = new RectF(10f, 20f, 100f, 50f);

            Assert.That(rect.Contains(9.9f, 30f), Is.False);
            Assert.That(rect.Contains(50f, 70.1f), Is.False);
        }

        [Test]
        public void PointAt_HalfHalf_ReturnsCenter()
        {
            var rect = new RectF(10f, 20f, 100f, 50f);

            (float x, float y) = rect.PointAt(0.5f, 0.5f);

            Assert.That(x, Is.EqualTo(rect.CenterX));
            Assert.That(y, Is.EqualTo(rect.CenterY));
        }

        [Test]
        public void Ctor_NegativeWidth_ThrowsArgumentException()
        {
            Assert.Catch<ArgumentException>(() => new RectF(0f, 0f, -1f, 10f));
        }

        [Test]
        public void Ctor_NaNPosition_ThrowsArgumentException()
        {
            Assert.Catch<ArgumentException>(() => new RectF(float.NaN, 0f, 1f, 1f));
        }
    }

    public class ScreenInfoTests
    {
        [Test]
        public void Ctor_ZeroWidth_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => new ScreenInfo(0f, 1920f, new RectF(0f, 0f, 1080f, 1920f)));
        }

        [Test]
        public void TryCreate_ZeroHeight_ReturnsFalse()
        {
            bool ok = ScreenInfo.TryCreate(1080f, 0f, new RectF(0f, 0f, 1080f, 1920f), out ScreenInfo info);

            Assert.That(ok, Is.False);
            Assert.That(info.IsValid, Is.False);
        }

        [Test]
        public void TryCreate_ValidInput_ReturnsTrue()
        {
            bool ok = ScreenInfo.TryCreate(1080f, 1920f, new RectF(0f, 0f, 1080f, 1920f), out ScreenInfo info);

            Assert.That(ok, Is.True);
            Assert.That(info.IsValid, Is.True);
        }

        [Test]
        public void Ctor_SafeAreaOutsideScreen_ClampsToScreen()
        {
            var info = new ScreenInfo(1080f, 1920f, new RectF(-20f, -10f, 1200f, 2000f));

            Assert.That(info.SafeArea, Is.EqualTo(new RectF(0f, 0f, 1080f, 1920f)));
        }

        [Test]
        public void Ctor_SafeAreaNotOverlappingScreen_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => new ScreenInfo(1080f, 1920f, new RectF(2000f, 0f, 100f, 100f)));
        }

        [Test]
        public void TryCreate_SafeAreaNotOverlappingScreen_ReturnsFalse()
        {
            bool ok = ScreenInfo.TryCreate(1080f, 1920f, new RectF(0f, 3000f, 1080f, 100f), out _);

            Assert.That(ok, Is.False);
        }
    }

    public class LayoutRegionTests
    {
        // 앵커가 씬·프리팹에 숫자로 저장한다. 숫자가 바뀌면 이미 배치된 앵커가 에러 없이 다른 영역을 가리킨다.
        [TestCase(LayoutRegion.SafeArea, 0)]
        [TestCase(LayoutRegion.Column, 1)]
        [TestCase(LayoutRegion.Hud, 2)]
        [TestCase(LayoutRegion.Battlefield, 3)]
        [TestCase(LayoutRegion.TurretLine, 4)]
        [TestCase(LayoutRegion.Grid, 5)]
        [TestCase(LayoutRegion.ActionBar, 6)]
        public void Value_SerializedInScenes_StaysFixed(LayoutRegion region, int expected)
        {
            Assert.That((int)region, Is.EqualTo(expected));
        }
    }

    public class LayoutSpecTests
    {
        [Test]
        public void CreateDefault_Validate_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => LayoutSpec.CreateDefault().Validate());
        }

        [Test]
        public void Validate_NegativeRatio_Throws()
        {
            LayoutSpec spec = LayoutSpec.CreateDefault();
            spec.Hud = new RegionRule(-0.1f, 120f, 180f);

            Assert.Catch<ArgumentException>(() => spec.Validate());
        }

        [Test]
        public void Validate_MinGreaterThanMax_Throws()
        {
            LayoutSpec spec = LayoutSpec.CreateDefault();
            spec.ActionBar = new RegionRule(0.09f, 300f, 200f);

            Assert.Catch<ArgumentException>(() => spec.Validate());
        }

        [Test]
        public void Validate_HeightRatiosExceedOne_Throws()
        {
            LayoutSpec spec = LayoutSpec.CreateDefault();
            spec.BattlefieldMinHeightRatio = 0.5f; // 0.07 + 0.09 + 0.09 + 0.40 + 0.50 = 1.15

            Assert.Catch<ArgumentException>(() => spec.Validate());
        }

        [Test]
        public void Validate_GridMinWidthAboveGridWidth_Throws()
        {
            LayoutSpec spec = LayoutSpec.CreateDefault();
            spec.GridMinWidthRatio = 0.95f;

            Assert.Catch<ArgumentException>(() => spec.Validate());
        }

        [Test]
        public void Validate_NaNValue_Throws()
        {
            LayoutSpec spec = LayoutSpec.CreateDefault();
            spec.MaxColumnAspect = float.NaN;

            Assert.Catch<ArgumentException>(() => spec.Validate());
        }

        [Test]
        public void Validate_TurretAnchorOutsideUnit_Throws()
        {
            LayoutSpec spec = LayoutSpec.CreateDefault();
            spec.TurretAnchorY = 1.5f;

            Assert.Catch<ArgumentException>(() => spec.Validate());
        }

        [Test]
        public void Clone_ModifyCopy_OriginalUnchanged()
        {
            LayoutSpec original = LayoutSpec.CreateDefault();

            LayoutSpec copy = original.Clone();
            copy.GridWidthRatio = 0.5f;
            copy.Hud = new RegionRule(0.1f, 1f, 2f);

            Assert.That(original.GridWidthRatio, Is.EqualTo(0.92f));
            Assert.That(original.Hud.HeightRatio, Is.EqualTo(0.07f));
        }
    }

    public class WorldMapperTests
    {
        private const float Tol = 1e-3f;

        private static WorldMapper MapperOf(ScreenInfo screen) => LayoutSolver.Solve(screen, LayoutSpec.CreateDefault()).Mapper;

        [Test]
        public void ToWorld_ColumnBottomCenter_ReturnsOrigin()
        {
            LayoutResult r = LayoutSolver.Solve(LayoutTestDevices.PhoneNotch1080x2400, LayoutSpec.CreateDefault());

            (float x, float y) = r.Mapper.ToWorld(r.Column.CenterX, r.Column.Y);

            Assert.That(x, Is.EqualTo(0f).Within(Tol));
            Assert.That(y, Is.EqualTo(0f).Within(Tol));
        }

        [Test]
        public void ToWorld_ColumnWidth_EqualsColumnWorldWidth()
        {
            LayoutResult r = LayoutSolver.Solve(LayoutTestDevices.Tablet1536x2048, LayoutSpec.CreateDefault());

            RectF world = r.Mapper.ToWorld(r.Column);

            Assert.That(world.Width, Is.EqualTo(9f).Within(Tol));
            Assert.That(world.CenterX, Is.EqualTo(0f).Within(Tol));
        }

        [Test]
        public void ToPixel_AfterToWorld_RoundTrips()
        {
            WorldMapper mapper = MapperOf(LayoutTestDevices.Tablet1536x2048);

            (float wx, float wy) = mapper.ToWorld(321f, 1234f);
            (float px, float py) = mapper.ToPixel(wx, wy);

            Assert.That(px, Is.EqualTo(321f).Within(Tol));
            Assert.That(py, Is.EqualTo(1234f).Within(Tol));
        }

        [Test]
        public void OrthoSize_1080x1920_Is8()
        {
            Assert.That(MapperOf(LayoutTestDevices.Phone916).OrthoSize, Is.EqualTo(8f).Within(Tol));
        }

        [Test]
        public void OrthoSize_Tablet1536x2048_Is7_2()
        {
            Assert.That(MapperOf(LayoutTestDevices.Tablet1536x2048).OrthoSize, Is.EqualTo(7.2f).Within(Tol));
        }

        [Test]
        public void OrthoSize_1080x2400_Is10()
        {
            Assert.That(MapperOf(LayoutTestDevices.PhoneNotch1080x2400).OrthoSize, Is.EqualTo(10f).Within(Tol));
        }

        [Test]
        public void OrthoSize_1440x3200_Is10()
        {
            Assert.That(MapperOf(LayoutTestDevices.Phone1440x3200).OrthoSize, Is.EqualTo(10f).Within(Tol));
        }

        [Test]
        public void CameraCenter_NotchSafeArea_ShiftsFromColumnCenter()
        {
            LayoutResult r = LayoutSolver.Solve(LayoutTestDevices.PhoneNotch1080x2400, LayoutSpec.CreateDefault());

            (float columnCenterX, float columnCenterY) = r.Mapper.ToWorld(r.Column.CenterX, r.Column.CenterY);
            (float camX, float camY) = r.Mapper.CameraCenter;

            Assert.That(camX, Is.EqualTo(columnCenterX).Within(Tol));
            Assert.That(camY, Is.GreaterThan(columnCenterY + Tol)); // 위 인셋(128)이 아래(63)보다 커서 화면 중심이 열 중심보다 위
        }

        [Test]
        public void ToWorld_BattlefieldRect_BottomIsAboveTurretLine()
        {
            LayoutResult r = LayoutSolver.Solve(LayoutTestDevices.Phone916, LayoutSpec.CreateDefault());

            RectF battlefield = r.Mapper.ToWorld(r.Battlefield);
            RectF turretLine = r.Mapper.ToWorld(r.TurretLine);

            Assert.That(battlefield.Y, Is.EqualTo(turretLine.YMax).Within(Tol));
        }
    }
}
