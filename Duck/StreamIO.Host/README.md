# StreamIO Host 가상 게임패드

Host는 모바일 입력을 가상 Xbox 360 컨트롤러에 반영합니다. 게임에서 실행 중인 프로세스를 선택할 필요는 없습니다.

## 사용 방법

1. PC에 [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases)가 설치되어 있어야 합니다.
2. StreamIO Host에서 **가상 Xbox 패드 사용**을 선택하고 Host를 시작합니다.
3. 모바일 StreamIO에서 Host의 IP 주소와 포트를 입력해 연결합니다.
4. Xbox 컨트롤러를 지원하는 게임에서 입력을 확인합니다. 일부 게임은 시작 전에 패드가 연결되어 있어야 합니다.

가상 패드 사용을 해제하면 입력을 화면으로만 확인할 수 있습니다. 모바일 연결이 종료되면 가상 패드 입력을 초기화합니다. Host를 중지하면 가상 패드를 해제합니다.

ViGEmBus와 ViGEm.NET은 지원이 종료되었습니다. 장기 배포 전에는 [공식 종료 안내](https://docs.nefarius.at/projects/ViGEm/End-of-Life/)를 확인하세요.
