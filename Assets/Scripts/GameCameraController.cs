using Core.Events;
using Assets.Game.Events;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Scripts
{

    /// <summary>
    /// Define os diferentes modos de câmera disponíveis no jogo.
    /// </summary>
    public enum CameraMode
    {
        /// <summary>Modo livre 3D onde a câmera segue o mouse do jogador.</summary>
        FollowMouse,
        /// <summary>Visão lateral fixa para visualização estratégica.</summary>
        SideView,
        /// <summary>Modo de foco em turno para batalhas estilo Persona/Exp 33.</summary>
        TurnFocus,
        /// <summary>Visão de topo para visualização estratégica elevada.</summary>
        TopView,
        Dialogue
    }
    /// <summary>
    /// Controlador de câmera do sistema de jogo que suporta múltiplos modos de visualização.
    /// Gerencia a posição, rotação e transições entre diferentes perspectivas de câmera incluindo
    /// follow do mouse, visões laterais, visões de topo e foco em turnos (estilo Persona).
    /// 
    /// A câmera utiliza um sistema de pivot duplo (Yaw para rotação horizontal e Pitch para rotação vertical)
    /// permitindo uma movimentação suave e controlada. Implementa colisão com o ambiente para evitar
    /// que a câmera atravesse objetos.
    /// </summary>
    public class YawPivot : MonoBehaviour
    {
        

        [Header("Estado Atual")]
        /// <summary>Modo de câmera atualmente ativo.</summary>
        public CameraMode currentMode = CameraMode.FollowMouse;

        [Header("Referências")]
        /// <summary>Transform do alvo que a câmera seguirá (geralmente o player).</summary>
        public Transform playerTarget;
        /// <summary>Transform do pivot de inclinação vertical (Pitch). Filho deste objeto.</summary>
        public Transform pitchPivot;
        /// <summary>Transform da câmera real. Filho do pitchPivot.</summary>
        public Transform cameraTransform;
        /// <summary>Referência ao controlador do player para sincronizar movimentação com modo de câmera.</summary>
        public PlayerController playerController;

        [Header("Configurações Gerais")]
        /// <summary>Velocidade de suavização do follow em relação ao alvo (quanto maior, mais rápido).</summary>
        public float followSmoothness = 14f;
        /// <summary>Velocidade de transição entre modos de câmera.</summary>
        public float transitionSpeed = 8f;

        [Header("Configurações de FollowMouse")]
        /// <summary>Sensibilidade do mouse para rotação da câmera.</summary>
        public float mouseSensitivity = 0.15f;
        /// <summary>Distância desejada entre câmera e alvo no modo FollowMouse.</summary>
        public float followDistance = 3.5f;
        /// <summary>Ângulo mínimo de inclinação da câmera em graus (olhando para cima).</summary>
        public float minPitchDegrees = -74.5f;
        /// <summary>Ângulo máximo de inclinação da câmera em graus (olhando para baixo).</summary>
        public float maxPitchDegrees = 74.5f;

        [Header("Configurações de SideView")]
        /// <summary>Ângulo de rotação horizontal (Yaw) para o modo SideView em graus.</summary>
        public float sideYawDeg = 90f;
        /// <summary>Ângulo de inclinação vertical (Pitch) para o modo SideView em graus.</summary>
        public float sidePitchDeg = 12f;
        /// <summary>Distância da câmera ao alvo no modo SideView.</summary>
        public float sideDistance = 6f;

        [Header("Configurações de TopView")]
        /// <summary>Ângulo de rotação horizontal (Yaw) para o modo TopView em graus.</summary>
        public float topYawDeg = 0f;
        /// <summary>Ângulo de inclinação vertical (Pitch) para o modo TopView em graus.</summary>
        public float topPitchDeg = 65f;
        /// <summary>Distância da câmera ao alvo no modo TopView.</summary>
        public float topDistance = 9f;

        [Header("4. Turn Focus")]
        /// <summary>Distância da câmera ao alvo no modo TurnFocus.</summary>
        public float turnDistance = 3.5f;
        /// <summary>Ângulo de inclinação vertical (Pitch) para o modo TurnFocus em graus.</summary>
        public float turnPitchDeg = 15f;
        /// <summary>Ângulo lateral de deslocamento da câmera em relação ao alvo em graus.</summary>
        public float turnSideAngleOffset = 25f;
        /// <summary>Deslocamento da câmera em relação ao alvo no modo TurnFocus para não colidir com o ombro.</summary>
        public float shoulderOffsetX = 0.65f;
        /// <summary>Velocidade do balanço suave da câmera quando ociosa no modo TurnFocus.</summary>
        public float turnIdleSwaySpeed = 1.2f;
        /// <summary>Amplitude do balanço suave da câmera quando ociosa no modo TurnFocus em graus.</summary>
        public float turnIdleSwayAmount = 4f;

        [Header("5. Dialogues")]
        public float dialogueDistance = 2.5f;
        public float dialoguePitchDeg = 12f;
        public float dialogueSideAngleOffset = 35f;
        public float dialogueShoulderOffsetX = 0.65f;
        public Transform testCube;

        [Header("Colisões de Camera")]
        /// <summary>Distância mínima a manter da câmera ao objeto colidido.</summary>
        public float minCollisionDistance = 0.5f;
        /// <summary>Raio da esfera usada para detectar colisões da câmera.</summary>
        public float collisionRadius = 0.3f;
        /// <summary>Máscara de layer para detectar objetos que colidem com a câmera.</summary>
        public LayerMask collisionLayers;

        [Header("Position Peek")]
        public float maxYawOffset = 10f;
        public float maxPitchOffset = 10f;
        public float lookSmoothness = 4f;

      
        // Variáveis privadas de estado
        private float _yawDeg;
        private float _pitchDeg;
        private float _currentDistance;
        private bool _isCursorLocked;

        // Variáveis privadas do modo TurnFocus
        private Transform _currentTurnSubject;
        private Transform _currentAimTarget;

        private Transform _currentDialogueSpeaker;
        private Transform _currentDialogueListener;
        private float _turnBaseYaw;
        private float _dialogueBaseYaw;
        private Vector2 _currentLookOffset;

        private bool _activatedBars = false;
        /// <summary>
        /// Inicializa o controlador de câmera e define o modo padrão.
        /// </summary>
        void Start()
        {
            _currentDistance = followDistance;
            SetMode(CameraMode.FollowMouse);
        }

        void OnEnable()
        {
            EventBus<TurnActorFocusEvent>.Subscribe(OnTurnActorFocus);
            EventBus<TurnAimTargetChangedEvent>.Subscribe(OnTurnAimTargetChanged);
            EventBus<CameraModeChangedEvent>.Subscribe(OnCameraModeChanged);
            EventBus<BattleStateChangedEvent>.Subscribe(OnBattleStateChanged);
        }

        void OnDisable()
        {
            EventBus<TurnActorFocusEvent>.Unsubscribe(OnTurnActorFocus);
            EventBus<TurnAimTargetChangedEvent>.Unsubscribe(OnTurnAimTargetChanged);
            EventBus<CameraModeChangedEvent>.Unsubscribe(OnCameraModeChanged);
            EventBus<BattleStateChangedEvent>.Unsubscribe(OnBattleStateChanged);
        }

        private void OnTurnActorFocus(TurnActorFocusEvent e) => FocusOnTurnActor(e.Actor, e.AimTarget, e.LookFromFront);
        private void OnTurnAimTargetChanged(TurnAimTargetChangedEvent e) => SetTurnAimTarget(e.NewTarget);
        private void OnCameraModeChanged(CameraModeChangedEvent e) => SetMode(e.Mode);

        private void OnBattleStateChanged(BattleStateChangedEvent e)
        {
            if (e.NewState == BattleState.Exploration || e.NewState == BattleState.Victory)
            {
                SetMode(CameraMode.FollowMouse);
            }
        }

        /// <summary>
        /// Atualiza a câmera a cada frame. Processa entrada do teclado para troca de modos
        /// e atualiza a câmera de acordo com o modo ativo.
        /// </summary>
        void LateUpdate()
        {
            float dt = Time.deltaTime;

            // Detecta entrada do teclado para mudar entre modos (teclas 1-4)
            if (Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame) SetMode(CameraMode.FollowMouse);
                if (Keyboard.current.digit2Key.wasPressedThisFrame) SetMode(CameraMode.SideView);
                if (Keyboard.current.digit3Key.wasPressedThisFrame) SetMode(CameraMode.TopView);
                if (Keyboard.current.digit4Key.wasPressedThisFrame) FocusOnDialogueSpeaker(playerTarget, testCube);
                if (Keyboard.current.digit5Key.wasPressedThisFrame) 
                {
                    if (!_activatedBars)
                    {
                        _activatedBars = true;
                        EventQueue.Enqueue(new CinemathicBarsEvent(true, 100f, 0.3f));
                        FocusOnDialogueSpeaker(playerTarget, testCube);
                    }
                    else
                    {
                        _activatedBars = false;
                        EventQueue.Enqueue(new CinemathicBarsEvent(false, 0f, 0.3f));
                        SetMode(CameraMode.FollowMouse);
                    }
                    
                }
            }

            // Atualiza a câmera de acordo com o modo ativo
            switch (currentMode)
            {
                case CameraMode.FollowMouse:
                    UpdateFollowMouse(dt);
                    break;
                case CameraMode.SideView:
                    UpdateFixedAngleFollow(sideYawDeg, sidePitchDeg, sideDistance, dt);
                    break;
                case CameraMode.TopView:
                    UpdateFixedAngleFollow(topYawDeg, topPitchDeg, topDistance, dt);
                    break;
                case CameraMode.TurnFocus:
                    UpdateTurnFocus(dt);
                    break;
                case CameraMode.Dialogue:
                    UpdateDialogueFocus(dt);
                    break;
            }
        }



        /// <summary>
        /// Atualiza a câmera no modo FollowMouse, seguindo o alvo e respondendo ao movimento do mouse.
        /// Permite travar o cursor com ESC ou clique do mouse e aplica colisão com o ambiente.
        /// </summary>
        /// <param name="dt">Delta time do frame atual.</param>
        private void UpdateFollowMouse(float dt)
        {
            if (playerTarget == null)
                return;

            // Alterna o estado do lock do cursor com ESC ou clique do mouse esquerdo
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetCursorLock(!_isCursorLocked);
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !_isCursorLocked)
            {
                SetCursorLock(true);
            }

            // Processa o movimento do mouse para rotação da câmera se o cursor estiver travado
            if (_isCursorLocked && Mouse.current != null)
            {
                Vector2 mouseDelta = Mouse.current.delta.ReadValue();
                _yawDeg += mouseDelta.x * mouseSensitivity;
                // Limita o ângulo de inclinação para evitar rotação errada
                _pitchDeg = Mathf.Clamp(_pitchDeg - mouseDelta.y * mouseSensitivity, minPitchDegrees, maxPitchDegrees);
            }
            // Suavização exponencial: começa lento e acelera, mantendo velocidade suave
            float followWeight = 1.0f - Mathf.Exp(-followSmoothness * dt);
            transform.position = Vector3.Lerp(transform.position, playerTarget.position, followWeight);
            transform.rotation = Quaternion.Euler(0f, _yawDeg, 0f);
            pitchPivot.localRotation = Quaternion.Euler(_pitchDeg, 0f, 0f);

            ApplyCameraDistanceWithCollision(followDistance, dt);

        }

        /// <summary>
        /// Atualiza a câmera em modo de ângulo fixo, seguindo suavemente o alvo com rotação e distância predefinidas.
        /// Utilizado pelos modos SideView e TopView.
        /// </summary>
        /// <param name="targetYaw">Ângulo de rotação horizontal desejado em graus.</param>
        /// <param name="targetPitch">Ângulo de inclinação vertical desejado em graus.</param>
        /// <param name="targetDist">Distância desejada da câmera ao alvo.</param>
        /// <param name="dt">Delta time do frame atual.</param>
        private void UpdateFixedAngleFollow(float targetYaw, float targetPitch, float targetDist, float dt)
        {
            if (playerTarget == null)
                return;

            // Interpolação de ângulos usando LerpAngle para transições suaves sem fazer giros indesejados

            // antigo:
            //_yawDeg = Mathf.LerpAngle(_yawDeg, targetYaw, 1f - Mathf.Exp(-followSmoothness * dt));
            //_pitchDeg = Mathf.LerpAngle(_pitchDeg, targetPitch, 1f - Mathf.Exp(-followSmoothness * dt));

            Vector2 mouseScreen = Mouse.current != null
                ? Mouse.current.position.ReadValue()
                : new Vector2(Screen.width / 2f, Screen.height / 2f);


            float normX = Mathf.Clamp((mouseScreen.x / Screen.width - 0.5f) - 0.5f, -0.5f, 0.5f);
            float normY = Mathf.Clamp((mouseScreen.y / Screen.height - 0.5f) - 0.5f, -0.5f, 0.5f);

            Vector2 desiredOffset = new Vector2(normX * maxYawOffset, -normY * maxPitchOffset);

            _currentLookOffset = Vector2.Lerp(_currentLookOffset, desiredOffset, 1f - Mathf.Exp(-lookSmoothness * dt));
            _yawDeg = Mathf.LerpAngle(_yawDeg, targetYaw + _currentLookOffset.x, 1f - Mathf.Exp(-lookSmoothness * dt));
            _pitchDeg = Mathf.LerpAngle(_pitchDeg, targetPitch + _currentLookOffset.y, 1f - Mathf.Exp(-lookSmoothness * dt));

            transform.position = Vector3.Lerp(transform.position, playerTarget.position, 1f - Mathf.Exp(-followSmoothness * dt));


            transform.rotation = Quaternion.Euler(0f, _yawDeg, 0f);
            pitchPivot.localRotation = Quaternion.Euler(_pitchDeg, 0f, 0f);

            ApplyCameraDistanceWithCollision(targetDist, dt);
        }

        /// <summary>
        /// Atualiza a câmera no modo TurnFocus (batalha estilo Persona), focando em um alvo específico
        /// com um balanço suave quando ociosa e transições animadas.
        /// </summary>
        /// <param name="dt">Delta time do frame atual.</param>
        private void UpdateTurnFocus(float dt)
        {
            if (_currentTurnSubject == null)
                return;

            if (_currentAimTarget != null)
            {
                Vector3 dirToTarget = _currentAimTarget.position - _currentTurnSubject.position;
                dirToTarget.y = 0f;
                if (dirToTarget.sqrMagnitude > 0.001f)
                {
                    _turnBaseYaw = Quaternion.LookRotation(dirToTarget).eulerAngles.y;
                }
            }
            // Balanço suave usando onda seno - cria um movimento natural de câmera quando observa o alvo
            float sway = Mathf.Sin(Time.time * turnIdleSwaySpeed) * turnIdleSwayAmount;
            float desiredYaw = _turnBaseYaw + sway;

            _yawDeg = Mathf.LerpAngle(_yawDeg, desiredYaw, 1f - Mathf.Exp(-transitionSpeed * dt));
            _pitchDeg = Mathf.LerpAngle(_pitchDeg, turnPitchDeg, 1f - Mathf.Exp(-transitionSpeed * dt));

            // Posiciona a câmera um pouco acima do alvo para uma vista mais dramática
            Vector3 targetPos = _currentTurnSubject.position + Vector3.up * 1.2f;
            transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-transitionSpeed * dt));
            transform.rotation = Quaternion.Euler(0f, _yawDeg, 0f);
            pitchPivot.localRotation = Quaternion.Euler(_pitchDeg, 0f, 0f);

            _currentDistance = Mathf.Lerp(_currentDistance, turnDistance, 1f - Mathf.Exp(-transitionSpeed * dt));
            Vector3 targetCamLocalPos = new Vector3(shoulderOffsetX, 0f, -_currentDistance);
            cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, targetCamLocalPos, 1f - Mathf.Exp(-transitionSpeed * dt));
        }

        private void UpdateDialogueFocus(float dt)
        {
            if (_currentDialogueSpeaker == null)
                return;

            if(_currentDialogueListener != null)
            {
                Vector3 dirToTarget = _currentDialogueListener.position - _currentDialogueSpeaker.position;
                if(dirToTarget.sqrMagnitude > 0.001f)
                {
                    _dialogueBaseYaw = Quaternion.LookRotation(dirToTarget).eulerAngles.y;
                }
            }

            _yawDeg = Mathf.Lerp(_yawDeg, _dialogueBaseYaw, 1f - Mathf.Exp(-transitionSpeed * dt));
            _pitchDeg = Mathf.Lerp(_pitchDeg, dialoguePitchDeg, 1f - Mathf.Exp(-transitionSpeed * dt));
            Vector3 targetPos = _currentDialogueSpeaker.position + (Vector3.left * 0.44f) + (Vector3.up * 1.3f) - (_currentDialogueSpeaker.forward * 0.3f);
            transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-transitionSpeed * dt));
            transform.rotation = Quaternion.Euler(0f, _yawDeg + -15f, 0f);
            pitchPivot.localRotation = Quaternion.Euler(_pitchDeg, 0f, 0f);
            _currentDistance = Mathf.Lerp(_currentDistance, dialogueDistance, 1f - Mathf.Exp(-transitionSpeed * dt));
            Vector3 targetCamLocalPos = new Vector3(shoulderOffsetX, 0f, -_currentDistance);
            cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, targetCamLocalPos, 1f - Mathf.Exp(-transitionSpeed * dt));

        }

        /// <summary>
        /// Define o modo TurnFocus da câmera, focando em um ator específico com posicionamento lateral.
        /// Comumente usado em sistemas de batalha baseados em turnos.
        /// </summary>
        /// <param name="actorTarget">Transform do ator a ser focado.</param>
        /// <param name="lookFromFront">Se verdadeiro, posiciona a câmera na frente do ator; se falso, na lateral.</param>
        public void FocusOnTurnActor(Transform actorTarget, Transform aimTarget = null, bool lookFromFront = false)
        {
            if (actorTarget == null)
                return;

            _currentTurnSubject = actorTarget;
            _currentAimTarget = aimTarget;
            SetMode(CameraMode.TurnFocus);

            if (_currentAimTarget != null)
            {
                Vector3 dirToTarget = _currentAimTarget.position - _currentTurnSubject.position;
                dirToTarget.y = 0f;
                if (dirToTarget.sqrMagnitude > 0.001f)
                {
                    _turnBaseYaw = Quaternion.LookRotation(dirToTarget).eulerAngles.y;
                    //float aimYaw = Mathf.Atan2(dirToTarget.x, dirToTarget.z) * Mathf.Rad2Deg;
                    //_turnBaseYaw = lookFromFront ? (aimYaw + 180f + turnSideAngleOffset) : (aimYaw + turnSideAngleOffset);
                }
            }
            else
            {
                float baseFacing = actorTarget.eulerAngles.y;
                _turnBaseYaw = lookFromFront ? (baseFacing + 180f) : baseFacing;
            }

            // Calcula a rotação base a partir da orientação do ator-alvo

        }

        public void FocusOnDialogueSpeaker(Transform speaker, Transform listener = null, bool lookFromFront = false)
        {
            if (speaker == null)
                return;

            _currentDialogueSpeaker = speaker;
            _currentDialogueListener = listener;
            SetMode(CameraMode.Dialogue);
            if(listener != null)
            {
                Vector3 dirToTarget = _currentDialogueListener.position - _currentDialogueSpeaker.position;
                dirToTarget.y = 0f;
                if(dirToTarget.sqrMagnitude > 0.001f)
                {
                    _dialogueBaseYaw = Quaternion.LookRotation(dirToTarget).eulerAngles.y;
                }
            }
            else
            {
                float baseFacing = speaker.eulerAngles.y;
                _dialogueBaseYaw = lookFromFront ? (baseFacing + 180f) : baseFacing;
            }
        }
        public void SetTurnAimTarget(Transform newEnemyTarget)
        {
            _currentAimTarget = newEnemyTarget;
        }
        /// <summary>
        /// Altera o modo da câmera, aplicando comportamentos específicos como travamento do cursor e controle do player.
        /// </summary>
        /// <param name="newMode">Novo modo de câmera a ser ativado.</param>
        public void SetMode(CameraMode newMode)
        {
            currentMode = newMode;

            // Trava o mouse apenas na exploração 3D livre
            bool lockMouse = (currentMode == CameraMode.FollowMouse);
            SetCursorLock(lockMouse);

            // Bloqueia o movimento livre do Player quando entrar em batalha de turnos
            if (playerController != null)
            {
                playerController.canMove = (currentMode != CameraMode.TurnFocus);
            }
        }

        /// <summary>
        /// Aplica a distância da câmera com detecção de colisão, afastando-a se um objeto bloquear o caminho.
        /// Utiliza uma esfera para verificar colisões e aproxima suavemente a câmera ao obstáculo.
        /// </summary>
        /// <param name="desiredDistance">Distância desejada da câmera ao pivot de inclinação.</param>
        /// <param name="dt">Delta time do frame atual.</param>
        private void ApplyCameraDistanceWithCollision(float desiredDistance, float dt)
        {
            if (cameraTransform == null || pitchPivot == null) return;

            Vector3 origin = pitchPivot.position;
            Vector3 direction = -pitchPivot.forward;
            float finalDistance = desiredDistance;

            if (Physics.SphereCast(origin, collisionRadius, direction, out RaycastHit hit, desiredDistance, collisionLayers, QueryTriggerInteraction.Ignore))
            {
                finalDistance = Mathf.Clamp(hit.distance - 0.05f, minCollisionDistance, desiredDistance);
            }
            
            if(finalDistance < _currentDistance)
            {
                _currentDistance = finalDistance;
            }
            else
            {
                _currentDistance = Mathf.Lerp(_currentDistance, finalDistance, 1f - Mathf.Exp(-25f * dt));
            }
            
            cameraTransform.localPosition = new Vector3(0f, 0f, -_currentDistance);

            Vector3 camWorldPos = cameraTransform.position;
            float checkHeight = 5f;
            Vector3 rayStart = new Vector3(camWorldPos.x, Mathf.Max(camWorldPos.y, origin.y) + checkHeight, camWorldPos.z);
            float maxCheckDist = (rayStart.y - camWorldPos.y) + collisionRadius;
            if (Physics.SphereCast(rayStart, collisionRadius, Vector3.down, out RaycastHit groundHit, maxCheckDist, collisionLayers, QueryTriggerInteraction.Ignore))
            {
                float minAllowedY = groundHit.point.y + collisionRadius;

                if (camWorldPos.y < minAllowedY)
                {
                    camWorldPos.y = minAllowedY;
                    cameraTransform.position = camWorldPos;
                    
                }

            }

        }

        /// <summary>
        /// Tranca ou destrava o cursor do mouse, controlando sua visibilidade e modo de bloqueio.
        /// </summary>
        /// <param name="locked">Se verdadeiro, trava o cursor no centro da tela; se falso, libera-o.</param>
        public void SetCursorLock(bool locked)
        {
            _isCursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

    }

}
