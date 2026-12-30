cbuffer cb : register(b0)
{
	float4x4 lightViewProj;
	float bias;
};

SamplerComparisonState cmp;
Texture2D<float> shadow;

float main(float3 texcoord : TEXCOORD) : SV_Target
{
	float o;

	float4 r0;
	float3 r1;
	r0.xyz = texcoord.xyz;
	r0.w = 1;
	r1.x = dot(r0, transpose(lightViewProj)[0]);
	r1.y = dot(r0, transpose(lightViewProj)[1]);
	r1.z = dot(r0, transpose(lightViewProj)[3]);
	r0.x = dot(r0, transpose(lightViewProj)[2]);
	r0.x = r0.x / r1.z;
	r0.yz = r1.xy / r1.zz;
	r0.yz = r0.yz * float2(0.5, -0.5) + float2(0.5, 0.5);
	r0.x = r0.x + -(bias);
	r0.w = shadow.SampleCmpLevelZero(cmp, r0.yz, r0.x, int2(-1, -1));
	r1.x = shadow.SampleCmpLevelZero(cmp, r0.yz, r0.x, int2(0, -1));
	r0.w = r0.w + r1.x;
	r1.x = shadow.SampleCmpLevelZero(cmp, r0.yz, r0.x, int2(1, -1));
	r0.w = r0.w + r1.x;
	r1.x = shadow.SampleCmpLevelZero(cmp, r0.yz, r0.x, int2(-1, 0));
	r0.w = r0.w + r1.x;
	r1.x = shadow.SampleCmpLevelZero(cmp, r0.yz, r0.x, int2(0, 0));
	r0.w = r0.w + r1.x;
	r1.x = shadow.SampleCmpLevelZero(cmp, r0.yz, r0.x, int2(1, 0));
	r0.w = r0.w + r1.x;
	r1.x = shadow.SampleCmpLevelZero(cmp, r0.yz, r0.x, int2(-1, 1));
	r0.w = r0.w + r1.x;
	r1.x = shadow.SampleCmpLevelZero(cmp, r0.yz, r0.x, int2(0, 1));
	r0.x = shadow.SampleCmpLevelZero(cmp, r0.yz, r0.x, int2(1, 1));
	r0.y = r0.w + r1.x;
	r0.x = r0.x + r0.y;
	o = r0.x * 0.111111112;

	return o;
}
