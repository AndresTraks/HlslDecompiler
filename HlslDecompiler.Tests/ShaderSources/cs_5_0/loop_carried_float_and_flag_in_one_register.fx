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
	uint t0 = Work.Load(sv_dispatchthreadid.x).x;
	uint2 t1 = (t0 >> uint2(8, 20)) & 4095;
	float2 t2 = (float2)t1;
	float t3 = Luma.Load(int3(t1, 0)).x;
	int t4 = t1.x + ((t0 << 1) & 2) - 1;
	float t5 = Luma.Load(int3(t4, t1.y, 0)).x;
	float t6 = t5 - t3;
	float t7 = (float)sign(t6);
	float t8 = 0.25 * abs(t6);
	float t9 = 0.00196850393 * (float)(t0 & 254);
	float2 t10 = t2 + float2((float)(t0 & 1), 0.5);
	float t11 = t3 + t5;
	float2 t12 = float2(22.5, 0);
	float2 t13 = float2(22.5, 0);
	for (uint t14 = 0; t14 < 7; t14 = t14 + 1) {
		float t15 = Luma.SampleLevel(S, float2(t10.x * Step.x, icb[t14].x * Step.y + t10.y * Step.y), 0).x;
		float t16 = -0.5 * t11 + t15;
		bool t17 = abs(t16) >= t8 && icb[t14].x < t13.x;
		float t18 = Luma.SampleLevel(S, float2(t10.x * Step.x, t10.y * Step.y - icb[t14].x * Step.y), 0).x;
		float t19 = -0.5 * t11 + t18;
		bool t20 = abs(t19) >= t8 && icb[t14].x < t12.x;
		t12 = t20 ? float2(icb[t14].x, asfloat(t7 == (float)sign(t19) ? -1 : 0)) : t12;
		t13 = t17 ? float2(icb[t14].x, asfloat(t7 == (float)sign(t16) ? -1 : 0)) : t13;
	}
	float t21 = max(t9, asfloat(asint(0.5 - min(t12.x, t13.x) / (t12.x + t13.x)) & asint(t12.x < t13.x ? t12.y : t13.y)));
	if (t21 > 0.00999999978) {
		Out[t1] = lerp(Src.Load(int3(t1, 0)).xyz, Queue.Load(sv_dispatchthreadid.x).xyz, t21);
	}
}
