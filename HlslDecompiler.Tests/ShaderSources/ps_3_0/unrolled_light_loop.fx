float4 lightPos[4] : register(c0);
float4 lightColor[4] : register(c4);
float3 ambient : register(c8);
sampler2D tex : register(s0);

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float2 texcoord2 : TEXCOORD2;
};

float4 main(PS_IN i) : COLOR
{
	float3 t0 = ambient;
	[unroll]
	for (int j = 0; j < 4; j++) {
		float3 t1 = lightPos[j].xyz - i.texcoord1;
		float t2 = saturate(dot(i.texcoord, normalize(t1)));
		float t3 = saturate(1 - dot(t1, t1) * lightPos[j].w);
		t0 += t2 * lightColor[j].xyz * t3;
	}
	return float4(t0 * tex2D(tex, i.texcoord2).xyz, tex2D(tex, i.texcoord2).w);
}
