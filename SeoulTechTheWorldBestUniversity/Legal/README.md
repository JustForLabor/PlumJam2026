# 라이선스 고지 보존

현재 에셋 감사와 조건은 [ASSET-LICENSES.md](../Docs/T05/ASSET-LICENSES.md)에 기록했습니다. 이 디렉터리의 라이선스는 해당 제3자 구성요소에만 적용됩니다.

`ThirdPartyNotices.txt`를 프로젝트 루트에 두고, 개별 원본 고지와 동일한 통합 고지를 `Assets/StreamingAssets/Legal`에 복사했습니다. 게임 내 고지 버튼·열람 화면은 제공하지 않습니다. Unity는 StreamingAssets 파일을 빌드에 포함하므로 배포 패키지에서도 보존됩니다. 웹 배포 또는 별도의 압축/배포 공정에서도 이 디렉터리를 제외하지 마세요.

## 업데이트

글꼴·샘플·패키지 변경 시 새 버전의 권리/조건을 확인하고 출처 기록을 갱신한 뒤 Unity가 패키지를 모두 resolve한 상태에서 프로젝트 루트 기준으로 실행합니다.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File AgentScripts/PrepareLegalNotices.ps1
unity command recompile --format json
unity command run_script --format json -- --file AgentScripts/VerifyAssetLicenses.cs
unity command run_script --format json -- --file AgentScripts/VerifyT05Art.cs
```

`PrepareLegalNotices.ps1`은 글꼴의 보존된 원본 고지와 설치된 패키지 최상위 LICENSE/NOTICE를 그대로 복제하고 통합 문서·SHA256 manifest를 갱신합니다. 이것은 새 에셋의 사용 허가를 자동 판정하는 기능은 아닙니다. 최초 Roboto NOTICE는 글꼴 옆에 보존하여 clean checkout에서도 재생성할 수 있습니다.

Unity 메뉴 `Tools/PlumJam/Validate asset licenses`로 양성 검사를 실행할 수 있습니다. 실제 빌드도 `IPreprocessBuildWithReport`에서 같은 검사를 수행합니다. `VerifyAssetLicenses.cs`는 추가로 한 고지를 잠시 변조하여 거부 여부를 확인하고 finally에서 원본 바이트를 복원합니다.

## 배포 확인

빌드 전 자동 검사가 통과해야 합니다. 최종 플랫폼 빌드에서는 `StreamingAssets/Legal`의 포함을 확인하세요. 이번 작업에서는 배포 입력 파일을 검증했으며 Android APK를 새로 빌드하거나 배포하지 않았습니다.

유효한 Unity 엔진 라이선스라는 계약 조건은 파일 해시 검사로 확인할 수 없습니다. 과거 git 이력에는 제거 전 EmojiOne이 남아 있으므로 수정 전 커밋을 배포하지 마세요. git 이력 변경·강제 푸시는 수행하지 않았습니다.
