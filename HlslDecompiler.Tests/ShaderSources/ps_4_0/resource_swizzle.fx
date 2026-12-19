cbuffer cb : register(b0)
{
	float4x4 invViewProj;
	float3 lightPos;
	float lightRange;
	float4 lightColour;
};

SamplerState samp;
Texture2D albedoTex;
Texture2D normalTex;
Texture2D depthTex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = albedoTex.Sample(samp, texcoord);
	float t1 = depthTex.Sample(samp, texcoord).x;
	float4 t2 = mul(float4(2 * texcoord - 1, t1, 1), invViewProj);
	float3 t3 = t2.xyz / t2.w;
	float3 t4 = lightPos - t3;
	float t5 = saturate(1 - length(t4) / lightRange);
	float3 t6 = normalTex.Sample(samp, texcoord).xyz;
	float t7 = saturate(dot(2 * t6 - 1, normalize(t4)));
	return t0 * lightColour * t7 * t5;
}
