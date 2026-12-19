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
	float t5 = 0.25 * abs(t2);
	float t6 = 0.00196850393 * (float)(Work.Load(sv_dispatchthreadid.x).x & 254);
	float2 t7 = t3 + float2((float)(Work.Load(sv_dispatchthreadid.x).x & 1), 0.5);
	float t8 = Luma.Load(int3(t1, t0.y, 0)).x + Luma.Load(int3(t0, 0)).x;
	float2 t9 = float2(22.5, 0);
	float2 t10 = float2(22.5, 0);
	for (uint t11 = 0; t11 < 7; t11 = t11 + 1) {
		float t12 = Luma.SampleLevel(S, float2(t7.x * Step.x, icb[t11].x * Step.y + t7.y * Step.y), 0).x;
		float t13 = -0.5 * t8 + t12;
		bool t14 = abs(t13) >= t5 && icb[t11].x < t10.x;
		float t15 = Luma.SampleLevel(S, float2(t7.x * Step.x, t7.y * Step.y - icb[t11].x * Step.y), 0).x;
		float t16 = -0.5 * t8 + t15;
		bool t17 = abs(t16) >= t5 && icb[t11].x < t9.x;
		t9 = t17 ? float2(icb[t11].x, asfloat(t4 == (float)sign(t16) ? -1 : 0)) : t9;
		t10 = t14 ? float2(icb[t11].x, asfloat(t4 == (float)sign(t13) ? -1 : 0)) : t10;
	}
	float t18 = max(t6, asfloat(asint(0.5 - min(t9.x, t10.x) / (t9.x + t10.x)) & asint(t9.x < t10.x ? t9.y : t10.y)));
	if (t18 > 0.00999999978) {
		Out[t0] = lerp(Src.Load(int3(t0, 0)).xyz, Queue.Load(sv_dispatchthreadid.x).xyz, t18);
	}
}
