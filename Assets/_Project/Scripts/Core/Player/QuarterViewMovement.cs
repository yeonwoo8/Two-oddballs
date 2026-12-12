using Unity.Mathematics;

namespace Game.Player
{
    /// <summary>
    /// 쿼터뷰 이동 계산. 입력(스틱/WASD)을 카메라 방향 기준의 월드 방향으로 바꾸고, 회전을 계산한다.
    /// 실행: 소유자 (자기 캐릭터 이동). 순수 C#, 프레임 시간은 인자로 받는다.
    /// </summary>
    public static class QuarterViewMovement
    {
        /// <summary>
        /// 입력을 수평 월드 방향으로 바꾼다. 카메라 yaw만큼 돌리고 길이는 1을 넘지 않게 한다 (대각선 가속 방지).
        /// </summary>
        /// <param name="input">x = 오른쪽, y = 위(화면 안쪽).</param>
        /// <param name="cameraYawDegrees">카메라가 바라보는 수평 각도 (월드 +Z 기준 시계 방향).</param>
        public static float3 ToWorldDirection(float2 input, float cameraYawDegrees)
        {
            float lengthSq = math.lengthsq(input);
            if (lengthSq < 1e-6f) return float3.zero;
            if (lengthSq > 1f) input = math.normalize(input);

            math.sincos(math.radians(cameraYawDegrees), out float sin, out float cos);
            // 화면 위쪽 = 카메라 forward(수평), 화면 오른쪽 = 카메라 right
            float3 forward = new float3(sin, 0f, cos);
            float3 right = new float3(cos, 0f, -sin);
            return forward * input.y + right * input.x;
        }

        /// <summary>수평 이동 속도 (m/s).</summary>
        public static float3 HorizontalVelocity(float2 input, float cameraYawDegrees, float speed)
            => ToWorldDirection(input, cameraYawDegrees) * speed;

        /// <summary>
        /// 땅에 붙어 있을 때 아래로 누르는 속도. 내리막에서는 땅이 수평 속도 × tan(경사)만큼 빨리 내려가므로,
        /// 걸을 수 있는 최대 경사 기준으로 더 세게 눌러야 발이 뜨지 않는다.
        /// </summary>
        /// <param name="baseStick">서 있을 때 누르는 속도 (음수).</param>
        public static float GroundedVerticalVelocity(float baseStick, float horizontalSpeed, float maxSlopeDegrees)
            => baseStick - horizontalSpeed * math.tan(math.radians(math.clamp(maxSlopeDegrees, 0f, 60f)));

        /// <summary>방향 벡터의 yaw (도, +Z 기준 시계 방향).</summary>
        public static float YawOf(float3 direction) => math.degrees(math.atan2(direction.x, direction.z));

        /// <summary>
        /// 현재 yaw에서 목표 yaw로 최대 maxDelta도만큼 짧은 쪽으로 돈다. 결과는 (-180, 180].
        /// </summary>
        public static float RotateYawTowards(float currentYaw, float targetYaw, float maxDelta)
        {
            float delta = DeltaAngle(currentYaw, targetYaw);
            float step = math.clamp(delta, -maxDelta, maxDelta);
            return WrapAngle(currentYaw + step);
        }

        /// <summary>a에서 b로 가는 가장 짧은 각도 차이 (-180, 180].</summary>
        public static float DeltaAngle(float a, float b) => WrapAngle(b - a);

        private static float WrapAngle(float angle)
        {
            angle %= 360f;
            if (angle > 180f) angle -= 360f;
            else if (angle <= -180f) angle += 360f;
            return angle;
        }
    }
}
