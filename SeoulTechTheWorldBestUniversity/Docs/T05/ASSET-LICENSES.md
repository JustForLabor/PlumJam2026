# 에셋 출처·라이선스 감사

2026-10-03 현재 `Assets`의 이미지·음원·글꼴·프리팹·씬·TMP 리소스와 설치된 패키지의 원본 LICENSE/NOTICE를 확인했습니다. 확인된 고지·라이선스 보존 조건을 아래처럼 적용했습니다. 실제 배포 APK/실기기의 검증과 이용자의 Unity 계약 자격 확인은 이번 파일 감사 범위에 포함하지 않습니다.

| 에셋 | 확인한 출처·조건 | 적용 결과 |
|---|---|---|
| T05 PNG 21종 | `AgentScripts/BuildT05Art.cs`가 도형·패턴을 생성. 외부 이미지·텍스처를 복사하지 않음 | 생성 코드로 출처를 보존. 별도 외부 미술 에셋 고지 없음 |
| T05 WAV 8종 | 같은 코드에서 파형 합성. 외부 녹음·샘플 사용 없음 | 생성 코드로 출처를 보존. 별도 외부 음원 고지 없음 |
| BossKill.wav | 사용자 직접 제작(2026-10-04 사용자 확인) | 직접 제작 에셋으로 프로젝트에 제공. 별도 외부 라이선스 고지 없음 |
| GameOver.wav | 사용자 직접 제작(2026-10-04 사용자 확인) | 직접 제작 에셋으로 프로젝트에 제공. 별도 외부 라이선스 고지 없음 |
| GameStart.wav | 사용자 직접 제작(2026-10-04 사용자 확인) | 직접 제작 에셋으로 프로젝트에 제공. 별도 외부 라이선스 고지 없음 |
| MergeBig.wav | 사용자 직접 제작(2026-10-04 사용자 확인) | 직접 제작 에셋으로 프로젝트에 제공. 별도 외부 라이선스 고지 없음 |
| UiBack.wav | 사용자 직접 제작(2026-10-04 사용자 확인) | 직접 제작 에셋으로 프로젝트에 제공. 별도 외부 라이선스 고지 없음 |
| WaveStart.wav | 사용자 직접 제작(2026-10-04 사용자 확인) | 직접 제작 에셋으로 프로젝트에 제공. 별도 외부 라이선스 고지 없음 |
| 기존 EnemyPlaceholder | `AgentScripts/BuildEnemyDemo.cs`의 흰 사각형 생성 코드 | 외부 이미지 사용 없음 |
| Pretendard Bold | [공식 저장소](https://github.com/orioncactus/pretendard), revision `7aeb0698819be2b4097dae8ec8fe6a795e5cf3ae`, `packages/pretendard/dist/public/static/alternative/Pretendard-Bold.ttf`. SIL OFL 1.1; Pretendard·Source·Inter·M PLUS 1 등의 Reserved Font Name 포함 | 원본 TTF 무수정, 저작권·OFL 전문 보존. 프로젝트 SDF 변환본과 family를 `PJ Korean UI SDF` / `PJ Korean UI`로 명명. 파생 글꼴도 OFL로 유지 |
| Black Ops One | [Google Fonts 공식 파일](https://github.com/google/fonts/tree/main/ofl/blackopsone), 2026-10-03 다운로드. SIL OFL 1.1 | 원본 TTF 무수정, 저작권·OFL 전문 보존. 프로젝트 ASCII SDF 변환본 `PJ Display SDF` / `PJ Display`, 한글 fallback 연결. 파생 글꼴도 OFL로 유지 |
| Liberation Sans 및 기존 SDF/머티리얼 | Unity TMP Essential Resources. Google 2010 / Red Hat 2012, SIL OFL 1.1 | 공급된 파일을 유지하고 원본 `LiberationSans - OFL.txt`를 배포 고지에도 복제 |
| Roboto Condensed Bold / EnemyNumbers | Unity 2D Pixel Perfect sample, `com.unity.2d.pixel-perfect@e3ae982b672d`. 원본 NOTICE의 `Copyright Google 2004`, Apache 2.0 | 원본 TTF 무수정. 전문과 원 저작권 고지를 보존. EnemyNumbers의 숫자 SDF 변환 사실을 별도 고지에 표시. `Roboto-Original-Notices.txt`도 글꼴 옆에 보존 |
| 적 프리팹·아트 테마·미리보기 씬 | 프로젝트 컴포넌트 + 위 생성 스프라이트 + 라이선스가 확인된 글꼴 | 포함된 글꼴/Unity 리소스의 조건을 같은 고지 묶음으로 처리 |
| TMP 셰이더·UGUI 및 Unity 템플릿/설정 | 설치된 Unity 공급 리소스. 패키지 원본 LICENSE/NOTICE와 [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) 적용 | 패키지 원본 고지와 Companion License 전문을 보존. 유효한 Unity 엔진 라이선스에 따른 제작·배포를 전제로 사용 |
| 설치된 Unity 패키지의 제3자 코드 | 설치 패키지 최상위 LICENSE/NOTICE 전체. MIT·BSD·Apache·Boost 등의 제3자 고지 및 2D Animation의 Eigen/libigl MPL 안내 포함 | 원본 56개를 해시와 함께 보존. 이번 작업은 패키지 코드를 수정하거나 Eigen/libigl 소스·바이너리를 별도로 가져오지 않음. 원본 고지의 라이선스/소스 링크 유지 |
| EmojiOne | TMP 기본 수입본의 정확한 버전과 적용 라이선스를 파일만으로 확정할 수 없음. 게임의 직접 참조는 없고 TMP 기본 fallback만 존재 | 이미지·sprite asset·JSON·불충분한 Attribution 및 meta를 제거하고 TMP 기본 sprite 참조를 null로 변경. 기존 git 이력에는 과거 파일이 남아 있으므로 과거 리비전을 그대로 배포하면 안 됨 |
| 사용자 제공 디자인 시안 | 사용자 답변: GPT-6.1로 생성 | AI 생성 출처를 기록. 원본 시안 이미지는 저장소/배포물에 포함하지 않음. 사용자와 OpenAI 사이의 출력물 권리 귀속은 [OpenAI 약관](https://openai.com/policies/row-terms-of-use/)에 따르며 독점성·제3자 권리 비침해를 보증하는 의미는 아님 |

OFL 글꼴은 게임과 함께 배포할 수 있으며 저작권 표시와 전문을 함께 보존해야 합니다. 글꼴만 단독 판매하거나 OFL 적용 글꼴을 독점 라이선스로 바꾸지 않습니다. 프로젝트에서 만든 SDF 변환본 이름은 Reserved Font Name과 구별했고 원본의 저작권 문구는 수정하지 않았습니다. 이 글꼴 사용 자체가 게임 전체를 OFL로 바꾸지는 않습니다. [SIL OFL 공식 FAQ](https://openfontlicense.org/ofl-faq/)

Apache 글꼴의 라이선스와 저작권 고지는 그대로 보존했고, 변환본의 생성 사실은 원본 NOTICE 밖에 기록했습니다. [Apache License 2.0](https://www.apache.org/licenses/LICENSE-2.0.html)

## 보존·배포

- 프로젝트 `ThirdPartyNotices.txt`: 크레딧, 출처, 변환 기록, 원본 라이선스/NOTICE 전체.
- `Legal/`: 원본 문서 사본, Unity 공식 원본 HTML, `LicenseManifest.json`의 SHA256 기록.
- `Assets/StreamingAssets/Legal/`: 개별 원본 고지와 통합 고지를 빌드에 포함.
- 게임 내 고지 버튼·열람 화면은 제공하지 않음. 자동 열람 컴포넌트와 Resources 사본을 제거하고 배포 고지 파일을 보존.
- A 결정(2026-10-04)에 따라 빌드를 중단시키는 라이선스 검사 코드와 검증 메뉴를 제거하고 고지 파일만 유지.

갱신/배포 절차는 [Legal/README.md](../../Legal/README.md)를 참고하세요. 에셋이나 패키지를 새로 도입하면 그 변경에 대한 라이선스 검토도 갱신해야 합니다. 이 감사는 현재 파일의 출처·조건 확인이며 제3자의 권리 주장 가능성을 법적으로 없애는 보증은 아닙니다.

## 원본 글꼴 SHA256

```text
Pretendard-Bold.ttf
C16B88C670D23E83FA1170C954CBC4822D3B8DAD3C3CDE15D798A94B43D97985

BlackOpsOne-Regular.ttf
282A825B5F294377387E3969F765408157DBEA8DA0F5D0AAE68C6BC704B145B3
```

검증: 56개 원본 고지·배포 payload SHA256 일치, 글꼴 원본 SHA256 일치. T05의 스프라이트 21종·한글 11,172자 원본 글리프·UI 글자/fallback·효과음 8종·적 프리팹 2종 검사 통과.

Roboto 원본도 공급 샘플과 SHA256이 일치했습니다. 게임 내 열람 기능과 빌드 전 검사 코드 제거 후에도 배포 고지는 유지합니다.
