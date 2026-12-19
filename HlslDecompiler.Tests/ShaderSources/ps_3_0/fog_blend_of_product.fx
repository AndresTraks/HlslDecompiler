float3 lightColor : register(c0);
float4 fogParams : register(c1);
float3 fogColor : register(c2);
sampler2D diffuseMap : register(s0);

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float texcoord2 : TEXCOORD2;
};

float4 main(PS_IN i) : COLOR
{
	float3 t0 = tex2D(diffuseMap, i.texcoord).xyz;
	return float4(lerp(i.texcoord1 * lightColor * t0, fogColor, saturate((i.texcoord2 - fogParams.x) * fogParams.y) * fogParams.z), tex2D(diffuseMap, i.texcoord).w);
}
