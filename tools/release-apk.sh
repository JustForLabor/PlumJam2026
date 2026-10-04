#!/usr/bin/env bash
# T38 RC·T39 최종 APK 빌드(Git Bash). 빌드·배포 규칙(10/4 확정):
#   APK 이름 MergeBlaster_v<버전>_<MMdd-HHmm>.apk, 버전 0.9(RC)·1.0(최종)·1.1 이후(수정판), versionCode = 버전 × 10, 일반 빌드(Development 끔),
#   main에 태그 v<버전>, APK는 GitHub Release에 첨부.
# 빌드 자체는 T18의 Game.EditorTools.AndroidBuild.BuildRelease(Assets/_Game/Editor/AndroidBuild.cs)를 그대로 부른다.
#
# 사용:
#   tools/release-apk.sh build <0.9|1.0|1.1…> [--project <Unity 프로젝트 폴더>] [--out <APK 폴더>] [--dry-run]
#       버전 반영(ProjectSettings bundleVersion·AndroidBundleVersionCode) → batchmode 일반 빌드 → Unity 부산물 되돌림 → 다음 할 일 출력.
#       --dry-run: 검사·계산·명령줄만 출력하고 파일을 바꾸거나 Unity를 띄우지 않는다.
#   tools/release-apk.sh publish <0.9|1.0|1.1…> <APK 경로> [--dry-run]
#       태그 v<버전>(현재 HEAD) 생성·push + GitHub Release 생성·APK 첨부. 사용자 확인 뒤에만 실행한다.
#
# 프로젝트 폴더는 짧은 경로의 별도 worktree(예: C:/GitHub/PJ-T18/SeoulTechTheWorldBestUniversity)를 쓴다.
#   이 PC는 LongPathsEnabled=0이라 .claude/worktrees/... 같은 긴 경로에서는 Gradle·IL2CPP 경로 제한에 걸릴 수 있다.
#   사용자 에디터가 연 폴더(C:/GitHub/PlumJam2026)에서는 실행하지 않는다(같은 프로젝트에 Unity 두 개 금지).
# 첫 빌드(새 Library 임포트 + IL2CPP)는 약 15분, 이후 약 3분.
set -euo pipefail

UNITY=${UNITY_EXE:-"C:/Program Files/Unity/Hub/Editor/6000.0.42f1/Editor/Unity.exe"}
REPO=${REPO:-JustForLabor/PlumJam2026}
USER_EDITOR_PROJECT="C:/GitHub/PlumJam2026/SeoulTechTheWorldBestUniversity"
# JDK17이 8.3 이름(NEWBIE~1.BOO)의 TEMP에 AF_UNIX 소켓을 못 만들어 Gradle이 "Unable to establish loopback connection"으로 실패한다.
BUILD_TEMP_WIN='C:\Temp\PJBuild'
BUILD_TEMP=C:/Temp/PJBuild
# 임포트·빌드 뒤 Unity가 고쳐 쓰는 파일(T18에서 확인). 커밋하지 않고 되돌린다. ProjectSettings.asset은 따로 처리한다.
UNITY_NOISE=(
  "Assets/_Game/Art/T05/Fonts/PJ Korean UI SDF.asset"
  "Assets/_Game/Art/Enemies/EnemyNumbers.asset"
  "Assets/Settings/UniversalRP.asset"
  "Assets/UniversalRenderPipelineGlobalSettings.asset"
  "ProjectSettings/EditorBuildSettings.asset"
  "ProjectSettings/GraphicsSettings.asset"
  "ProjectSettings/ShaderGraphSettings.asset"
)

die() { echo "[release-apk] 오류: $*" >&2; exit 1; }
# 실제 실행이면 멈추고, dry-run이면 경고만 하고 나머지 검사를 계속 보여 준다.
check() { if [[ $DRY_RUN == 1 ]]; then echo "[release-apk] (dry-run 경고) $*" >&2; else die "$*"; fi; }
say() { echo "[release-apk] $*"; }
run() { if [[ $DRY_RUN == 1 ]]; then echo "  (dry-run) $*"; else "$@"; fi; }

usage() { sed -n '7,13p' "$0" | sed 's/^# \{0,1\}//'; exit 2; }

# 0.9 → 9, 1.0 → 10, 1.1 → 11. 소수 한 자리만 허용(규칙상 버전은 0.1·0.9·1.0·1.1…).
version_code() {
  [[ $1 =~ ^([0-9]+)\.([0-9])$ ]] || die "버전은 '0.9'·'1.0'처럼 소수 한 자리여야 합니다: '$1'"
  local code=$(( 10#${BASH_REMATCH[1]} * 10 + 10#${BASH_REMATCH[2]} ))
  (( code >= 1 )) || die "versionCode가 1 이상이어야 합니다: 버전 $1"
  echo "$code"
}

# ProjectSettings.asset의 bundleVersion·AndroidBundleVersionCode 두 줄만 바꾼다. 줄이 정확히 하나씩 없으면 멈춘다.
set_version() {
  local asset=$1 ver=$2 code=$3
  [[ $(grep -c '^  bundleVersion: ' "$asset") == 1 ]] || die "$asset에 'bundleVersion:' 줄이 하나가 아닙니다."
  [[ $(grep -c '^  AndroidBundleVersionCode: ' "$asset") == 1 ]] || die "$asset에 'AndroidBundleVersionCode:' 줄이 하나가 아닙니다."
  perl -pi -e "s/^  bundleVersion: .*/  bundleVersion: $ver/; s/^  AndroidBundleVersionCode: .*/  AndroidBundleVersionCode: $code/" "$asset"
}

cmd_build() {
  local ver="" project="" out=""
  while (( $# )); do
    case $1 in
      --project) project=${2:?--project 뒤에 폴더}; shift 2 ;;
      --out) out=${2:?--out 뒤에 폴더}; shift 2 ;;
      --dry-run) DRY_RUN=1; shift ;;
      -*) die "모르는 옵션 $1" ;;
      *) [[ -z $ver ]] || die "버전은 하나만: $1"; ver=$1; shift ;;
    esac
  done
  [[ -n $ver ]] || usage
  local code; code=$(version_code "$ver")

  if [[ -z $project ]]; then
    project="$(git -C "$(dirname "$0")" rev-parse --show-toplevel)/SeoulTechTheWorldBestUniversity"
  fi
  [[ -d $project/Assets && -f $project/ProjectSettings/ProjectSettings.asset ]] || die "Unity 프로젝트 폴더가 아닙니다: $project"
  project=$(cd "$project" && pwd -W 2>/dev/null || pwd)
  [[ ${project,,} != "${USER_EDITOR_PROJECT,,}" ]] || die "사용자 에디터가 연 폴더입니다. 짧은 경로의 빌드 전용 worktree를 --project로 주세요."
  (( ${#project} <= 60 )) || say "경고: 프로젝트 경로가 ${#project}자입니다. LongPathsEnabled=0이라 Gradle·IL2CPP가 실패할 수 있으니 짧은 worktree(예: C:/GitHub/PJ-Build)를 권합니다."
  [[ -f $project/Assets/_Game/Editor/AndroidBuild.cs ]] || check "Assets/_Game/Editor/AndroidBuild.cs가 없습니다. T18(빌드 스크립트)이 병합된 main에서 실행하세요."
  [[ -x $UNITY || $DRY_RUN == 1 ]] || die "Unity를 찾을 수 없습니다: $UNITY (UNITY_EXE로 지정)"

  local top; top=$(git -C "$project" rev-parse --show-toplevel)
  local rel=${project#"$top"/}
  local dirty; dirty=$(git -C "$top" status --porcelain -- "$rel")
  [[ -z $dirty ]] || check "빌드할 worktree에 커밋 안 된 변경이 있습니다(되돌리거나 커밋한 뒤 실행):"$'\n'"$dirty"
  git -C "$top" fetch -q origin main || say "경고: origin fetch 실패 — main 비교를 건너뜁니다."
  local head main; head=$(git -C "$top" rev-parse --short HEAD); main=$(git -C "$top" rev-parse --short origin/main 2>/dev/null || echo "?")
  [[ $head == "$main" ]] || say "경고: HEAD $head가 origin/main $main과 다릅니다. RC·최종은 main 커밋으로 빌드합니다."

  [[ -n $out ]] || out="$project/Builds/Android"
  local stamp; stamp=$(date +%Y%m%d-%H%M%S)
  local log="$project/Logs/release-apk-v$ver-$stamp.log"
  local asset="$project/ProjectSettings/ProjectSettings.asset"

  say "버전 $ver (versionCode $code) · 일반 빌드(Development 끔) · HEAD $head"
  say "프로젝트 $project"
  say "APK 폴더 $out · 로그 $log"

  run set_version "$asset" "$ver" "$code"
  run mkdir -p "$BUILD_TEMP" "$out"
  say "Unity batchmode 빌드 시작(첫 빌드 약 15분, 이후 약 3분)"
  local t0=$SECONDS status=0
  if [[ $DRY_RUN == 1 ]]; then
    echo "  (dry-run) TEMP='$BUILD_TEMP_WIN' TMP='$BUILD_TEMP_WIN' JAVA_TOOL_OPTIONS='-Djdk.net.unixdomain.tmpdir=$BUILD_TEMP_WIN -Djava.io.tmpdir=$BUILD_TEMP_WIN' \"$UNITY\" -batchmode -quit -projectPath \"$project\" -buildTarget Android -executeMethod Game.EditorTools.AndroidBuild.BuildRelease -buildOutput \"$out\" -logFile \"$log\""
  else
    TEMP=$BUILD_TEMP_WIN TMP=$BUILD_TEMP_WIN \
    JAVA_TOOL_OPTIONS="-Djdk.net.unixdomain.tmpdir=$BUILD_TEMP_WIN -Djava.io.tmpdir=$BUILD_TEMP_WIN" \
      "$UNITY" -batchmode -quit -projectPath "$project" -buildTarget Android \
      -executeMethod Game.EditorTools.AndroidBuild.BuildRelease -buildOutput "$out" -logFile "$log" || status=$?
  fi

  # Unity 부산물 되돌림. ProjectSettings.asset은 Unity가 preloadedAssets 등을 바꾸므로 원본으로 되돌린 뒤 버전 두 줄만 다시 적용한다.
  say "Unity 부산물 되돌림"
  for f in "${UNITY_NOISE[@]}"; do
    if git -C "$top" ls-files --error-unmatch -- "$rel/$f" >/dev/null 2>&1; then run git -C "$top" checkout -q -- "$rel/$f"; fi
  done
  run rm -f "$project"/Assets/Resources/PerformanceTestRunInfo*
  git -C "$top" ls-files --error-unmatch -- "$rel/ProjectSettings/SceneTemplateSettings.json" >/dev/null 2>&1 \
    || run rm -f "$project/ProjectSettings/SceneTemplateSettings.json"
  run git -C "$top" checkout -q -- "$rel/ProjectSettings/ProjectSettings.asset"
  run set_version "$asset" "$ver" "$code"

  if [[ $DRY_RUN == 1 ]]; then
    say "dry-run 끝. 실제 빌드는 --dry-run을 빼고 실행하세요."
    return 0
  fi
  if (( status != 0 )); then
    grep -E 'error CS|\[Build\]|BuildFailedException|Exception' "$log" | tail -15 >&2 || true
    die "Unity 빌드 실패(종료 코드 $status, $(( SECONDS - t0 ))초). 로그: $log"
  fi

  local apk; apk=$(ls -t "$out"/MergeBlaster_v"$ver"_*.apk 2>/dev/null | head -1)
  [[ -n $apk && -f $apk ]] || die "빌드는 끝났지만 $out에 MergeBlaster_v${ver}_*.apk가 없습니다. 로그: $log"
  local size; size=$(du -m "$apk" | cut -f1)
  say "완료 $(( SECONDS - t0 ))초 · $apk (${size}MB)"
  echo
  say "남은 변경(버전 두 줄만 있어야 함):"
  git -C "$top" status --short -- "$rel"
  echo
  cat <<EOF
다음 할 일(사용자 확인 뒤):
  1) 버전 커밋을 main에 반영: git -C "$top" commit -m "T38 버전 $ver (versionCode $code)" -- "$rel/ProjectSettings/ProjectSettings.asset" → PR·병합
  2) 기기 설치 확인: adb install -r "$apk"
  3) 태그·Release(버전 커밋이 main에 들어간 뒤 그 커밋에서): tools/release-apk.sh publish $ver "$apk"
  4) Notion 변경 로그에 Release 링크 1행
EOF
}

cmd_publish() {
  local ver="" apk=""
  while (( $# )); do
    case $1 in
      --dry-run) DRY_RUN=1; shift ;;
      -*) die "모르는 옵션 $1" ;;
      *) if [[ -z $ver ]]; then ver=$1; elif [[ -z $apk ]]; then apk=$1; else die "인자가 너무 많습니다: $1"; fi; shift ;;
    esac
  done
  [[ -n $ver && -n $apk ]] || usage
  version_code "$ver" >/dev/null
  [[ -f $apk ]] || die "APK가 없습니다: $apk"
  [[ $(basename "$apk") == MergeBlaster_v"$ver"_*.apk ]] || die "APK 이름이 버전 $ver와 맞지 않습니다: $(basename "$apk")"
  local tag="v$ver" top; top=$(git -C "$(dirname "$0")" rev-parse --show-toplevel)
  ! git -C "$top" rev-parse -q --verify "refs/tags/$tag" >/dev/null || die "태그 $tag가 이미 있습니다."
  local head; head=$(git -C "$top" rev-parse --short HEAD)
  local in_settings; in_settings=$(git -C "$top" show HEAD:SeoulTechTheWorldBestUniversity/ProjectSettings/ProjectSettings.asset | grep '^  bundleVersion: ' | awk '{print $2}')
  [[ $in_settings == "$ver" ]] || die "HEAD $head의 bundleVersion이 $in_settings입니다. 버전 $ver 커밋이 들어간 main 커밋에서 실행하세요."
  git -C "$top" fetch -q origin main
  git -C "$top" merge-base --is-ancestor HEAD origin/main || die "HEAD $head가 origin/main에 들어 있지 않습니다. main에 병합된 커밋에 태그를 겁니다."
  local title notes
  if [[ $ver != 0.* ]]; then title="머지 블래스터 v$ver"; else title="머지 블래스터 v$ver (RC)"; fi
  notes="빌드 커밋 $head · $(basename "$apk") · 일반 빌드(Development 끔), debug 서명(사이드로드 설치용)"
  say "태그 $tag → $head, Release '$title'에 $(basename "$apk") 첨부"
  run git -C "$top" tag -a "$tag" -m "$title" HEAD
  run git -C "$top" push origin "$tag"
  run gh release create "$tag" "$apk" --repo "$REPO" --title "$title" --notes "$notes"
  [[ $DRY_RUN == 1 ]] || say "완료: https://github.com/$REPO/releases/tag/$tag"
}

DRY_RUN=0
case ${1:-} in
  build) shift; cmd_build "$@" ;;
  publish) shift; cmd_publish "$@" ;;
  *) usage ;;
esac
