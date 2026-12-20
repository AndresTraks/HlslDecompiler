float4 lightPos[4] : register(c0);
float4 lightColor[4] : register(c4);
float3 eye : register(c8);
sampler2D tex : register(s0);

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float2 texcoord2 : TEXCOORD2;
};

float4 main(PS_IN i) : COLOR
{
	float3 t0 = normalize(i.texcoord);
	float3 t1 = normalize(eye - i.texcoord1);
	float3 t2 = 0;
	float3 t3 = 0;
	[unroll]
	for (int i_ = 0; i_ < 4; i_++) {
		float3 t4 = normalize(lightPos[i_].xyz - i.texcoord1);
		float t5 = pow(saturate(dot(reflect(-t4, t0), t1)), 16);
		float t6 = saturate(dot(t0, t4));
		t2 += t5 * lightColor[i_].xyz;
		t3 += t6 * lightColor[i_].xyz;
	}
	return float4(t2 + tex2D(tex, i.texcoord2).xyz * t3, tex2D(tex, i.texcoord2).w);
}
