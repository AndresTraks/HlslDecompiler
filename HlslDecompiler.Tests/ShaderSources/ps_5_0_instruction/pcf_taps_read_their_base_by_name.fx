cbuffer C : register(b0)
{
	float4x4 lvp;
	float bias;
	float2 texel;
};

SamplerComparisonState cmp;
Texture2D<float> sm;

float main(float3 texcoord : TEXCOORD) : SV_Target
{
	float o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.xyz = texcoord.xyz;
	r0.w = 1;
	r1.x = dot(r0, transpose(lvp)[0]);
	r1.y = dot(r0, transpose(lvp)[1]);
	r1.z = dot(r0, transpose(lvp)[2]);
	r0.x = dot(r0, transpose(lvp)[3]);
	r0.xyz = r1.xyz / r0.xxx;
	r1.xy = r0.xy * float2(0.5, -0.5);
	r1.zw = r0.xy * float2(0.5, -0.5) + float2(0.5, 0.5);
	r2.xw = texel.xy;
	r2.yz = float2(0.5, 0.5);
	r1 = r1.zyxw + r2;
	r0.z = r0.z + -(bias);
	r0.xy = r0.xy * float2(0.5, -0.5) + float2(0.5, 0.5);
	r0.w = sm.SampleCmpLevelZero(cmp, r1.xy, r0.z);
	r1.x = sm.SampleCmpLevelZero(cmp, r1.zw, r0.z);
	r1.y = sm.SampleCmpLevelZero(cmp, r0.xy, r0.z);
	r0.xy = r0.xy + texel.xy;
	r0.x = sm.SampleCmpLevelZero(cmp, r0.xy, r0.z);
	r0.y = r0.w + r1.y;
	r0.y = r1.x + r0.y;
	r0.x = r0.x + r0.y;
	o = r0.x * 0.25;

	return o;
}
