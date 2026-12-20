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
	for (int i_ = 0; i_ < 4; i_++) {
		float3 t1 = lightPos[i_].xyz - i.texcoord1;
		float t2 = saturate(dot(i.texcoord, normalize(t1)));
		float t3 = saturate(-lightPos[i_].w * dot(t1, t1) + 1);
		t0 += t2 * lightColor[i_].xyz * t3;
	}
	return float4(t0 * tex2D(tex, i.texcoord2).xyz, tex2D(tex, i.texcoord2).w);
}
