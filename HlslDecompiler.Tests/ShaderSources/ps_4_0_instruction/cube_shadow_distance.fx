cbuffer L : register(b0)
{
	float3 lightPos;
	float lightRange;
	float3 lightColor;
	float bias;
};

SamplerComparisonState cmp;
SamplerState lin;
TextureCube<float> shadowCube;
Texture2D diffuseTex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 texcoord : TEXCOORD;
	float3 normal : NORMAL;
	float2 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.x = dot(i.normal.xyz, i.normal.xyz);
	r0.x = rsqrt(r0.x);
	r0.xyz = r0.xxx * i.normal.xyz;
	r1.xyz = -(i.texcoord.xyz) + lightPos.xyz;
	r0.w = dot(r1.xyz, r1.xyz);
	r0.w = sqrt(r0.w);
	r1.xyz = r1.xyz / r0.www;
	r0.w = r0.w / lightRange;
	r0.x = saturate(dot(r0.xyz, r1.xyz));
	r1.xyz = -(r1.xyz);
	r2 = diffuseTex.Sample(lin, i.texcoord1.xy);
	r2.xyz = r2.xyz * lightColor.xyz;
	r0.xyz = r0.xxx * r2.xyz;
	r1.w = r0.w + -(bias);
	r0.w = saturate(r0.w);
	r0.w = -(r0.w) + 1;
	r0.w = r0.w * r0.w;
	r1.x = shadowCube.SampleCmpLevelZero(cmp, r1.xyz, r1.w);
	r0.xyz = r0.xyz * r1.xxx;
	o.xyz = r0.xyz * r0.www;
	o.w = 1;

	return o;
}
