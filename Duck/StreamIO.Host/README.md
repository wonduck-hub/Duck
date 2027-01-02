# StreamIO Host 가상 게임패드

Host는 모바일 입력을 가상 Xbox 360 컨트롤러에 반영합니다. 게임에서 실행 중인 프로세스를 선택할 필요는 없습니다.

## 사용 방법

1. StreamIO Host를 실행하고 관리자 권한 요청을 허용합니다. 가상 패드 생성에는 관리자 권한이 필요합니다.
2. StreamIO Host에서 **가상 Xbox 패드 사용**을 선택하고 Host를 시작합니다. 첫 실행 시 HIDMaestro 드라이버가 자동으로 설치되므로 잠시 기다립니다.
3. 모바일 StreamIO에서 Host의 IP 주소와 포트를 입력해 연결합니다.
4. Xbox 컨트롤러를 지원하는 게임에서 입력을 확인합니다. 일부 게임은 시작 전에 패드가 연결되어 있어야 합니다.

가상 패드 사용을 해제하면 입력을 화면으로만 확인할 수 있습니다. 모바일 연결이 종료되면 가상 패드 입력을 초기화합니다. Host를 중지하면 가상 패드를 해제합니다.

가상 패드는 [HIDMaestro](https://github.com/hifihedgehog/HIDMaestro) 2.4.5의 `xbox-360-wired` 프로필을 사용합니다. HIDMaestro는 MIT 라이선스이며, 라이선스와 제3자 고지는 `ThirdParty` 폴더에 있습니다.
