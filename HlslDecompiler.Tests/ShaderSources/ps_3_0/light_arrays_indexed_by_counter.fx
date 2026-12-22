int count : register(i0);
float4 lightPos[8];
float4 lightCol[8];
sampler2D albedo;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float3 texcoord2 : TEXCOORD2;
};

float4 main(PS_IN i) : COLOR
{
	float3 t0 = normalize(i.texcoord2);
	float3 t1 = 0;
	for (int i_ = 0; i_ < count; i_++) {
		float3 t2 = lightPos[i_].xyz - i.texcoord1;
		float t3 = saturate(dot(t0, normalize(t2)));
		float t4 = dot(t2, t2) * lightPos[i_].w + 1;
		t1 += t3 * lightCol[i_].xyz / t4;
	}
	return float4(tex2D(albedo, i.texcoord).xyz * t1, 1);
}
