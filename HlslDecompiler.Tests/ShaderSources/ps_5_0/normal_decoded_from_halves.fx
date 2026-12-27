Texture2D<uint2> gbuffer;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	int2 t0 = (int2)sv_position.xy;
	uint2 t1 = gbuffer.Load(int3(t0, 0));
	float t2 = f16tof32(t1.x >> 16);
	float t3 = f16tof32(t1.x);
	return float4(0.5 * float3(t3, t2, sqrt(max(1 - dot(float2(t3, t2), float2(t3, t2)), 0))) + 0.5, 0.00392156886 * (float)(t1.y & 255) * (-0.00392156886 * (float)((t1.y >> 8) & 255) + 1));
}
