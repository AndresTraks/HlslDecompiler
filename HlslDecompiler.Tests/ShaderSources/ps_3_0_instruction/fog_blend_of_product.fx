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
	float4 o;

	float4 r0;
	float4 r1;
	float3 r2;
	r0.x = -fogParams.x + i.texcoord2.x;
	r0.x = saturate(r0.x * fogParams.y);
	r0.x = r0.x * fogParams.z;
	r0.yzw = lightColor.xyz * i.texcoord1.xyz;
	r1 = tex2D(diffuseMap, i.texcoord.xy);
	r2 = r0.yzw * r1.xyz;
	r0.yzw = r1.xyz * -r0.yzw + fogColor.xyz;
	o.w = r1.w;
	o.xyz = r0.xxx * r0.yzw + r2.xyz;

	return o;
}
