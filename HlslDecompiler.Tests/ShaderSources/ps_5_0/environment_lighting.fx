cbuffer Lighting : register(b0)
{
	float4x4 lightViewProjection[3];
	float3 cascadeSplits;
	float shadowBias;
	float3 lightColor;
	float exposure;
};

SamplerState trilinear;
SamplerComparisonState shadowSampler;
TextureCube environment;
Texture2DArray<float> shadowMaps;
Texture2D<float2> brdfLut;

struct PS_IN
{
	noperspective float4 sv_position : SV_Position;
	float3 position : POSITION;
	float texcoord1 : TEXCOORD1;
	float3 normal : NORMAL;
	float3 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	uint t0 = i.sv_position.w < cascadeSplits.x ? 0 : i.sv_position.w < cascadeSplits.y ? 1 : 2;
	float4 t1 = mul(float4(i.position, 1), lightViewProjection[t0]);
	float3 t2 = t1.xyz / t1.w;
	float3 t3 = normalize(i.normal);
	float3 t4 = normalize(i.texcoord);
	float t5 = saturate(dot(t3, t4));
	float2 t6 = brdfLut.Sample(trilinear, float2(t5, i.texcoord1)).xy;
	float t7 = t6.x + t6.y;
	float3 t8 = environment.SampleLevel(trilinear, reflect(-t4, t3), 6 * i.texcoord1).xyz;
	float3 t9 = environment.SampleLevel(trilinear, t3, 6).xyz;
	float t10 = shadowMaps.SampleCmpLevelZero(shadowSampler, float3(float2(0.5, -0.5) * t2.xy + 0.5, (float)t0), t2.z - shadowBias).x;
	return float4(pow(1 - exp(-(t7 * t8 + t9) * lightColor * t10 * exposure), 0.454545468), 1);
}
