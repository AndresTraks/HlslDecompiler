float3 cameraPosition;
float ior;
samplerCUBE environment : register(s0);

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float3 t0 = normalize(i.texcoord - cameraPosition);
	float3 t1 = normalize(i.texcoord1);
	float t2 = 1 - saturate(dot(-t0, t1));
	float t3 = t2 * t2;
	float t4 = t2 * (t3 * t3);
	float3 t5 = texCUBE(environment, reflect(t0, t1)).xyz;
	float3 t6 = texCUBE(environment, refract(t0, t1, 0.75)).xyz;
	float3 t7 = texCUBE(environment, refract(t0, t1, 1 / ior)).xyz;
	return float4(lerp(0.5 * t7 + 0.5 * t6, t5, t4), 1);
}
