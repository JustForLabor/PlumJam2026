# Android 16KB 경고

Unity 6000.0.42f1은 공식 16KB 지원 버전(6000.0.38f1 이상)에 포함된다. 이 프로젝트에서 사용하던 Burst 1.8.19는 지원 이전 버전이므로 1.8.21로 명시적으로 올린다. 엔진 버전·ProjectSettings는 바꾸지 않는다.

설치된 6000.0.42f1 Android 모듈의 arm64 Release/Development libunity.so·libmain.so, NDK r27c의 libc++_shared.so는 llvm-readelf로 확인한 모든 LOAD 세그먼트 정렬이 0x4000이다. 이것은 도구 설치본의 결과이며 경고가 나온 APK 안의 파일을 확인한 결과는 아니다. 해당 APK의 다른 라이브러리에서 나온 '알 수 없는 오류'를 곧바로 4KB 정렬 오류로 단정하지 않는다.

## 새 APK 확인

1. Burst 패키지 업데이트가 반영된 프로젝트에서 APK를 새로 빌드한다. 일반 배포용은 `PlumJam/Build/Android APK (Release)`를 사용한다. Development를 끄는 것과 16KB 정렬은 별개의 조건이다.
2. `python tools/check-android-16kb.py <APK 경로>`로 arm64-v8a/x86_64의 각 .so를 확인한다. ELF LOAD의 최소 정렬·파일/주소 오프셋 일치와, 압축되지 않은 라이브러리의 APK ZIP 16KB 정렬을 확인한다. 파일을 변경하지 않는다. FAIL은 종료 코드 1, 입력 오류는 2다.
3. Android SDK Build-Tools 35 이상에서는 `zipalign -v -c -P 16 4 <APK 경로>`로 교차 확인한다. Unity 6000.0.42f1에 동봉된 Build-Tools 34는 이 명령의 필요한 버전보다 낮다.
4. 마지막으로 16KB 페이지 크기의 실제 기기에서 설치·실행한다. ELF/ZIP 정렬 통과만으로 모든 실행 호환성을 보장하지 않는다.

Unity 6000.0.42f1 기본 AGP는 8.3.0이다. Google Play에 AAB를 올리는 경우 AGP 8.5.1 미만의 bundletool ZIP 정렬 문제는 별도 확인해야 한다. 이번 수정은 기존 APK 빌드 흐름을 사용하며 AGP 또는 NDK 설치본을 임의로 변경하지 않는다. 경고 숨김용 pageSizeCompat 설정도 추가하지 않는다.

공식 근거:
- Unity Android 플랫폼 팀: https://discussions.unity.com/t/android-unity-engine-support-for-16-kb-memory-page-sizes-android-15/1589588
- Burst 1.8.21 변경 기록: https://docs.unity3d.com/Packages/com.unity.burst@1.8/changelog/CHANGELOG.html
- Android ELF/ZIP 검사: https://developer.android.com/guide/practices/page-sizes

## 이번 변경의 검증 범위

- 검사 도구의 회귀 테스트 6/6 통과: 4KB/16KB ELF, LOAD 오프셋 불일치, 잘린 ELF, 비압축 ZIP 정렬과 압축 ZIP, 64비트 라이브러리 없는 APK.
- Burst 1.8.21의 LICENSE·Third Party Notices 원문을 갱신하고 기존 StreamingAssets .meta GUID를 보존했다. 배포 고지와 매니페스트 해시를 확인했다.
- 경고가 나온 APK와 새 빌드 APK는 아직 검사하지 못했다. 실제 기기의 경고 제거 여부도 미확인이다. 패키지 업데이트만으로 기존 설치 APK가 바뀌지는 않으므로 반드시 새로 빌드·설치한다.
