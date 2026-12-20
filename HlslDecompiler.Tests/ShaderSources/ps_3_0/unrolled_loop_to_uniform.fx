float4 lightPos[4] : register(c0);
float4 lightColor[4] : register(c4);
float4 fogParams : register(c8);
float3 fogColor : register(c9);
int lightCount;
sampler2D diffuseMap : register(s0);

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float3 texcoord2 : TEXCOORD2;
	float texcoord3 : TEXCOORD3;
};

float4 main(PS_IN i) : COLOR
{
	float4 t0 = tex2D(diffuseMap, i.texcoord);
	clip(t0.w - 0.5);
	float3 t1 = normalize(i.texcoord2);
	float3 t2 = 0.100000001;
	for (int i_ = 0; i_ < lightCount; i_++) {
		float3 t4 = lightPos[i_].xyz - i.texcoord1;
		float t5 = saturate(dot(t1, normalize(t4)));
		float t6 = saturate(-lightPos[i_].w * dot(t4, t4) + 1);
		t2 += t5 * lightColor[i_].xyz * t6;
	}
	float t3 = saturate((i.texcoord3 - fogParams.x) * fogParams.y);
	return float4(-t3 >= 0 ? t0.xyz * t2 : lerp(t0.xyz * t2, fogColor, t3 * fogParams.z), t0.w);
}
