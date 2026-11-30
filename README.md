# 🔬⚡ Um Laboratório na Palma da Mão

Aplicação educacional interativa em **Realidade Aumentada (AR)** desenvolvida na **Unity** com **Google ARCore**, projetada para o ensino prático de circuitos elétricos simples e da **Lei de Ohm** com foco em acessibilidade e usabilidade (incluindo suporte visual e sonoro adaptado para estudantes com TEA).

---

## 🖨️ 1. Download e Impressão das Cartas AR (PDF)

Para utilizar o aplicativo, é necessário imprimir as **5 cartas físicas (marcadores AR)** que representam os componentes eletrônicos do laboratório.

O arquivo PDF pronto para impressão está localizado na pasta de fácil acesso na raiz deste repositório:

- 📂 **Pasta:** [`Cartas_Para_Impressao/`](./Cartas_Para_Impressao/)
- 📄 **Arquivo PDF para Download/Impressão:** [**`Cartas_Para_Impressao/Cartas_AR_Laboratorio_na_Palma_da_Mao.pdf`**](./Cartas_Para_Impressao/Cartas_AR_Laboratorio_na_Palma_da_Mao.pdf)

### Cartas incluídas no PDF:
1. **Bateria 1,5V** (`BATERIA 1,5V`) — Fonte de tensão contínua com terminais positivo (`+`) e negativo (`-`).
2. **Lâmpada Incandescente** (`INCANDESCENT BULB`) — Carga luminosa que acende quando o circuito é fechado corretamente.
3. **Resistor** (`RESISTOR`) — Componente limitador de corrente para o Desafio 1.
4. **Cabos Jumper Multi** (`CABOS JUMPER MULTI`) — Condutor elétrico para fechar a malha do circuito.
5. **Potenciômetro** (`POTENCIÔMETRO`) — Resistor variável ($0\,\Omega$ a $100\,\Omega$) utilizado no Desafio 2 para controlar o brilho da lâmpada em tempo real.

### Dicas para uma melhor leitura pela câmera AR:
- Imprima em folha **A4 colorida**, preferencialmente em **papel fosco (sulfite comum ou couché fosco)** para evitar reflexos de luz na câmera.
- Configure a impressora para **Tamanho Real (100% / Sem escala)**.
- **Recorte cada carta individualmente** seguindo a borda externa para poder movimentá-las e aproximá-las livremente sobre a mesa durante a montagem do circuito.

---

## 🛠️ 2. Como Configurar a Unity para Rodar o Projeto

### 2.1. Instalação do Unity Hub e Editor
1. Baixe e instale o [**Unity Hub**](https://unity.com/download).
2. Instale a versão do Editor utilizada no projeto:
   - **Versão da Unity:** `6000.6.8f1` (**Unity 6** ou compatível da série `6000.x`).
3. Durante a instalação do Editor no Unity Hub, marque obrigatoriamente o módulo **Android Build Support** e expanda-o para incluir:
   - ✅ **Android Build Support**
   - ✅ **Android SDK & NDK Tools**
   - ✅ **OpenJDK**

### 2.2. Abrindo o Projeto na Unity
1. Clone este repositório na sua máquina:
   ```bash
   git clone https://github.com/Joaopf2/Um-Laboratorio-na-Palma-da-M-o.git
   ```
2. Abra o **Unity Hub** e clique em **Add > Add project from disk**.
3. Selecione a pasta do projeto Unity:
   ```text
   Um-Laboratorio-na-Palma-da-M-o/lab_na_mao
   ```
4. Aguarde a Unity importar os pacotes e compilar os scripts.

---

## 🌐 3. Como Baixar e Configurar o Google ARCore

O rastreamento das cartas em Realidade Aumentada utiliza o **AR Foundation** integrado ao **Google ARCore**.

### 3.1. Links Oficiais do Google ARCore
- 📖 **Documentação Oficial do Google ARCore:** [https://developers.google.com/ar](https://developers.google.com/ar)
- 📦 **Guia do ARCore XR Plugin para Unity:** [https://developers.google.com/ar/develop/unity-arf/getting-started-ar-foundation](https://developers.google.com/ar/develop/unity-arf/getting-started-ar-foundation)
- 💻 **Repositório / Releases do ARCore SDK:** [https://github.com/google-ar/arcore-unity-extensions](https://github.com/google-ar/arcore-unity-extensions)
- 📱 **Dispositivos Android Compatíveis com ARCore:** [https://developers.google.com/ar/devices](https://developers.google.com/ar/devices)
- ▶️ **Google Play Services for AR (obrigatório no celular):** [https://play.google.com/store/apps/details?id=com.google.ar.core](https://play.google.com/store/apps/details?id=com.google.ar.core)

### 3.2. Configurando o ARCore na Máquina (Dentro da Unity)
Os pacotes já estão declarados no arquivo [`lab_na_mao/Packages/manifest.json`](./lab_na_mao/Packages/manifest.json), mas caso precise verificar ou configurar manualmente em uma nova instalação:

1. No menu superior da Unity, abra **Window > Package Manager**.
2. Em **Packages: Unity Registry**, verifique se os seguintes pacotes estão instalados:
   - **AR Foundation** (`com.unity.xr.arfoundation` — versão `6.6.2`)
   - **Google ARCore XR Plugin** (`com.unity.xr.arcore` — versão `6.6.2`)
3. Abra **Edit > Project Settings** e acesse a aba **XR Plug-in Management**:
   - Selecione a aba **Android** (ícone do robô Android).
   - Em **Plug-in Providers**, marque a caixa ✅ **Google ARCore**.
4. Em **XR Plug-in Management > Google ARCore**:
   - **Requirement:** `Required`
   - **Depth:** `Optional`
5. Ainda em **Edit > Project Settings**, acesse a aba **Player** (seção **Android**) e confirme os requisitos exigidos pelo ARCore:
   - Em **Other Settings > Rendering**:
     - Desmarque **Auto Graphics API** e mantenha **OpenGLES3** (ou **Vulkan** se suportado pelo aparelho).
   - Em **Other Settings > Identification**:
     - **Minimum API Level:** `Android 8.0 'Oreo' (API Level 26)` ou superior.
   - Em **Other Settings > Configuration**:
     - **Scripting Backend:** `IL2CPP`
     - **Target Architectures:** marque ✅ **ARM64** (obrigatório para o Google ARCore)
     - **Active Input Handling:** `Both`

---

## 📱 4. Como Compilar o APK e Testar no Telefone

### 4.1. Preparando o Smartphone Android
1. Certifique-se de que o smartphone possui o aplicativo [**Google Play Services para RA (ARCore)**](https://play.google.com/store/apps/details?id=com.google.ar.core) instalado e atualizado pela Play Store.
2. Ative o **Modo do Desenvolvedor** no celular:
   - Vá em **Configurações > Sobre o telefone > Informações do software**.
   - Toque **7 vezes** seguidas em **Número de compilação** (*Build Number*) até aparecer a mensagem *"Você agora é um desenvolvedor!"*.
3. Ative a **Depuração USB**:
   - Volte em **Configurações > Opções do desenvolvedor** e ative a chave **Depuração USB**.
4. Conecte o celular ao computador via cabo USB e toque em **Permitir** na janela *"Permitir depuração USB?"* que aparecerá na tela do aparelho.

### 4.2. Compilando o APK na Unity
1. Na Unity, abra **File > Build Profiles** (ou **File > Build Settings**).
2. Selecione a plataforma **Android**; caso ainda não esteja ativa, clique em **Switch Platform**.
3. Em **Scene List** (Cenas no Build), confirme que as 3 cenas estão marcadas e na seguinte ordem:
   - `[0]` `Assets/_project/Scenes/MainMenu.unity`
   - `[1]` `Assets/_project/Scenes/Challenge1.unity`
   - `[2]` `Assets/_project/Scenes/Challenge2.unity`
4. Você pode testar no telefone de duas formas:

#### Opção A — Instalar e rodar direto via Cabo USB (`Build And Run`)
1. Com o celular conectado e desbloqueado, selecione seu aparelho no campo **Run Device** dentro da janela de Build.
2. Clique em **Build And Run**.
3. Escolha um nome para o arquivo (ex.: `LaboratorioNaMao.apk`) e clique em **Save**.
4. Ao finalizar a compilação, a Unity instalará e abrirá o aplicativo automaticamente no seu celular.

#### Opção B — Gerar o arquivo `.apk` e instalar manualmente (`Build`)
1. Clique apenas em **Build** e salve o arquivo `LaboratorioNaMao.apk` no computador.
2. Transfira o arquivo `.apk` para o celular (via cabo USB, Google Drive, WhatsApp ou comando `adb install -r LaboratorioNaMao.apk`).
3. No celular, abra o gerenciador de arquivos, toque sobre o `LaboratorioNaMao.apk`, autorize a instalação de fontes desconhecidas (se solicitado) e toque em **Instalar**.

---

## 📂 5. Estrutura Principal do Repositório

```text
Um-Laboratorio-na-Palma-da-M-o/
├── Cartas_Para_Impressao/
│   └── Cartas_AR_Laboratorio_na_Palma_da_Mao.pdf   # PDF com as 5 cartas AR para impressão
├── lab_na_mao/                                     # Projeto Unity (Unity 6 - 6000.6.8f1)
│   ├── Assets/
│   │   └── _project/
│   │       ├── Audio/                              # Efeitos sonoros e trilha do menu/desafios
│   │       ├── Materials/                          # Materiais 3D (Bateria, Cabo, Lâmpada, etc.)
│   │       ├── Prefabs/                            # Prefabs 3D instanciados sobre as cartas AR
│   │       ├── Scenes/                             # Cenas: MainMenu, Challenge1 e Challenge2
│   │       ├── Scripts/                            # Scripts C# modulares do projeto
│   │       └── Textures/                           # Texturas 2D e mapas metálicos
│   ├── Packages/
│   │   └── manifest.json                           # Dependências Unity (AR Foundation & ARCore)
│   └── ProjectSettings/                            # Configurações do projeto e build Android
└── README.md                                       # Este guia de documentação
```

