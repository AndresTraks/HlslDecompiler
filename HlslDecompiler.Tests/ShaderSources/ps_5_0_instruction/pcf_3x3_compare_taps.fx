cbuffer C : register(b0)
{
	float2 texel;
};

SamplerComparisonState cmp;
Texture2D<float> shadowMap;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float3 r0;
	float4 r1;
	r0.xy = i.texcoord.xy + -(texel.xy);
	r0.x = shadowMap.SampleCmpLevelZero(cmp, r0.xy, i.texcoord.z);
	r1 = texel.xyxy * float4(0, -1, 1, -1) + i.texcoord.xyxy;
	r0.y = shadowMap.SampleCmpLevelZero(cmp, r1.xy, i.texcoord.z);
	r0.z = shadowMap.SampleCmpLevelZero(cmp, r1.zw, i.texcoord.z);
	r0.x = r0.y + r0.x;
	r0.x = r0.z + r0.x;
	r1 = texel.xyxy * float4(-1, 0, 1, 0) + i.texcoord.xyxy;
	r0.y = shadowMap.SampleCmpLevelZero(cmp, r1.xy, i.texcoord.z);
	r0.z = shadowMap.SampleCmpLevelZero(cmp, r1.zw, i.texcoord.z);
	r0.x = r0.y + r0.x;
	r0.y = shadowMap.SampleCmpLevelZero(cmp, i.texcoord.xy, i.texcoord.z);
	r0.x = r0.y + r0.x;
	r0.x = r0.z + r0.x;
	r1 = texel.xyxy * float4(-1, 1, 0, 1) + i.texcoord.xyxy;
	r0.y = shadowMap.SampleCmpLevelZero(cmp, r1.xy, i.texcoord.z);
	r0.z = shadowMap.SampleCmpLevelZero(cmp, r1.zw, i.texcoord.z);
	r0.x = r0.y + r0.x;
	r0.x = r0.z + r0.x;
	r0.yz = i.texcoord.xy + texel.xy;
	r0.y = shadowMap.SampleCmpLevelZero(cmp, r0.yz, i.texcoord.z);
	r0.x = r0.y + r0.x;
	o = r0.x * float4(0.111111112, 0.111111112, 0.111111112, 0.111111112);

	return o;
}
