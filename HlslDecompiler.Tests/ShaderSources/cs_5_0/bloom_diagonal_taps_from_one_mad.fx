cbuffer Down : register(b0)
{
	float2 texel;
	float threshold;
	float pad;
};

SamplerState linearClamp;
Texture2D src;
RWTexture2D<float4> dst : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float2 t0 = ((float2)sv_dispatchthreadid.xy + 0.5) * texel;
	float2 t1 = 2 * t0 + texel;
	float2 t2 = 2 * t0 - texel;
	float3 t3 = src.SampleLevel(linearClamp, t2, 0).xyz;
	float3 t4 = src.SampleLevel(linearClamp, t1, 0).xyz;
	float2 t5 = 2 * t0;
	float4 t6 = t5.xyxy + float4(1, -1, -1, 1) * texel.xyxy;
	float3 t7 = src.SampleLevel(linearClamp, t5, 0).xyz;
	float3 t8 = src.SampleLevel(linearClamp, t6.xy, 0).xyz;
	float3 t9 = src.SampleLevel(linearClamp, t6.zw, 0).xyz;
	float3 t10 = 0.5 * t7 + 0.125 * (t3 + t8 + t9 + t4);
	float t11 = max(t10.z, max(t10.x, t10.y));
	float t12 = max(t11 - threshold, 0) / max(t11, 0.0000999999975);
	dst[sv_dispatchthreadid.xy] = float4(t10 * t12, 1);
}
