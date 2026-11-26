cbuffer C : register(b0)
{
	float2 Step;
};

static const float4 icb[8] =
{
	float4(1, 0, 0, 0),
	float4(1.5, 0, 0, 0),
	float4(2, 0, 0, 0),
	float4(3, 0, 0, 0),
	float4(5, 0, 0, 0),
	float4(8, 0, 0, 0),
	float4(12, 0, 0, 0),
	float4(22.5, 0, 0, 0),
};

SamplerState S;
Texture2D<float> Luma;
Buffer<uint> Work;
Texture2D<float3> Src;
Buffer<float3> Queue;
RWTexture2D<float3> Out : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint2 t0 = (Work.Load(sv_dispatchthreadid.x).x >> uint2(8, 20)) & 4095;
	int t1 = t0.x + ((Work.Load(sv_dispatchthreadid.x).x << 1) & 2) - 1;
	float t2 = Luma.Load(int3(t1, t0.y, 0)).x - Luma.Load(int3(t0, 0)).x;
	float2 t3 = (float2)t0;
	float t4 = (float)sign(t2);
	float4 t5 = float4(0.25 * abs(t2), 0.00196850393 * (float)(Work.Load(sv_dispatchthreadid.x).x & 254), t3.x + (float)(Work.Load(sv_dispatchthreadid.x).x & 1), t3.y + 0.5);
	float t6 = Luma.Load(int3(t1, t0.y, 0)).x + Luma.Load(int3(t0, 0)).x;
	float2 t7 = float2(22.5, 0);
	float2 t8 = float2(22.5, 0);
	for (uint t9 = 0; t9 < 7; t9 = t9 + 1) {
		float t10 = Luma.SampleLevel(S, float2(t5.z * Step.x, t5.w * Step.y + Step.y * icb[t9].x), 0).x;
		float t11 = -0.5 * t6 + t10;
		bool t12 = abs(t11) >= t5.x && icb[t9].x < t8.x;
		float t13 = Luma.SampleLevel(S, float2(t5.z * Step.x, t5.w * Step.y - Step.y * icb[t9].x), 0).x;
		float t14 = -0.5 * t6 + t13;
		bool t15 = abs(t14) >= t5.x && icb[t9].x < t7.x;
		t7 = t15 ? float2(icb[t9].x, asfloat(t4 == (float)sign(t14) ? -1 : 0)) : t7;
		t8 = t12 ? float2(icb[t9].x, asfloat(t4 == (float)sign(t11) ? -1 : 0)) : t8;
	}
	float t16 = max(asfloat(asint(0.5 - min(t7.x, t8.x) / (t7.x + t8.x)) & asint(t7.x < t8.x ? t7.y : t8.y)), t5.y);
	if (t16 > 0.00999999978) {
		Out[t0] = lerp(Src.Load(int3(t0, 0)).xyz, Queue.Load(sv_dispatchthreadid.x).xyz, t16);
	}
}
