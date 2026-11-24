float2 rcpSize;

static const float4 icb[7] =
{
	float4(1, 0, 0, 0),
	float4(1.5, 0, 0, 0),
	float4(2, 0, 0, 0),
	float4(3, 0, 0, 0),
	float4(4, 0, 0, 0),
	float4(8, 0, 0, 0),
	float4(12, 0, 0, 0),
};

SamplerState smp;
Texture2D<float> src;
RWTexture2D<float3> dst : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float2 t0 = (float2)sv_dispatchthreadid.xy + 0.5;
	float t1 = 0;
	for (uint t2 = 0; t2 < 7; t2 = t2 + 1) {
		float t3 = src.SampleLevel(smp, float2(t0.x * rcpSize.x + rcpSize.x * icb[t2].x, t0.y * rcpSize.y), 0).x;
		t1 = max(t1, t3);
	}
	float3 t4;
	if (t1 > 0.00999999978) {
		t4 = float3(2 * t1, -2 * t1 + 1, 0);
	} else {
		t4 = float3(0, 0, 0.25);
	}
	dst[sv_dispatchthreadid.xy] = t4;
}
