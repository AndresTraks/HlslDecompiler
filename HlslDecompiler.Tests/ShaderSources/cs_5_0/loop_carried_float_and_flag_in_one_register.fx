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
	float t2 = Luma.Load(int3(t1, 0)).x;
	float t3 = Luma.Load(int3(t1.x + ((t0 << 1) & 2) - 1, t1.y, 0)).x;
	float t4 = t3 - t2;
	float2 t5 = (float2)t1;
	float t6 = (float)sign(t4);
	float t7 = 0.25 * abs(t4);
	float t8 = 0.00196850393 * (float)(t0 & 254);
	float2 t9 = t5 + float2((float)(t0 & 1), 0.5);
	float t10 = t2 + t3;
	float2 t11 = float2(22.5, 0);
	float2 t12 = float2(22.5, 0);
	for (uint t13 = 0; t13 < 7; t13++) {
		float t14 = Luma.SampleLevel(S, float2(t9.x * Step.x, icb[t13].x * Step.y + t9.y * Step.y), 0).x;
		float t15 = -0.5 * t10 + t14;
		bool t16 = abs(t15) >= t7 && icb[t13].x < t12.x;
		float t17 = Luma.SampleLevel(S, float2(t9.x * Step.x, t9.y * Step.y - icb[t13].x * Step.y), 0).x;
		float t18 = -0.5 * t10 + t17;
		bool t19 = abs(t18) >= t7 && icb[t13].x < t11.x;
		t11 = t19 ? float2(icb[t13].x, asfloat(t6 == (float)sign(t18) ? -1 : 0)) : t11;
		t12 = t16 ? float2(icb[t13].x, asfloat(t6 == (float)sign(t15) ? -1 : 0)) : t12;
	}
	float t20 = max(t8, asfloat(asint(0.5 - min(t11.x, t12.x) / (t11.x + t12.x)) & asint(t11.x < t12.x ? t11.y : t12.y)));
	if (t20 > 0.00999999978) {
		Out[t1] = lerp(Src.Load(int3(t1, 0)).xyz, Queue.Load(sv_dispatchthreadid.x).xyz, t20);
	}
}
