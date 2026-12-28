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
	float4 r0;
	float3 r1;
	float3 r2;
	float4 r3;
	float3 r4;
	r0.xy = (float2)(uint2)sv_dispatchthreadid.xy;
	r0.xy = r0.xy + float2(0.5, 0.5);
	r0.xy = r0.xy * texel.xy;
	r0.zw = r0.xy * float2(2, 2) + -(texel.xy);
	r1 = src.SampleLevel(linearClamp, r0.zw, 0).xyz;
	r0.zw = r0.xy + r0.xy;
	r0.xy = r0.xy * float2(2, 2) + texel.xy;
	r2 = src.SampleLevel(linearClamp, r0.xy, 0).xyz;
	r3 = texel.xyxy * float4(1, -1, -1, 1) + r0.zwzw;
	r0.xyz = src.SampleLevel(linearClamp, r0.zw, 0).xyz;
	r0.xyz = r0.xyz * float3(0.5, 0.5, 0.5);
	r4 = src.SampleLevel(linearClamp, r3.xy, 0).xyz;
	r3.xyz = src.SampleLevel(linearClamp, r3.zw, 0).xyz;
	r1 = r1.xyz + r4.xyz;
	r1 = r3.xyz + r1.xyz;
	r1 = r2.xyz + r1.xyz;
	r0.xyz = r1.xyz * float3(0.125, 0.125, 0.125) + r0.xyz;
	r0.w = max(r0.y, r0.x);
	r0.w = max(r0.z, r0.w);
	r1.x = r0.w + -(threshold);
	r0.w = max(r0.w, 0.0000999999975);
	r1.x = max(r1.x, 0);
	r0.w = r1.x / r0.w;
	r0.xyz = r0.www * r0.xyz;
	r0.w = 1;
	dst[sv_dispatchthreadid.xy] = r0;
}
