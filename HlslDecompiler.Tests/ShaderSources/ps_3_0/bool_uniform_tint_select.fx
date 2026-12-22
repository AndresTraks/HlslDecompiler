float4 tint;
bool useTint;
float gamma;
sampler2D tex;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float vface : VFACE;
};

float4 main(PS_IN i) : COLOR
{
	float4 t0 = tex2D(tex, i.texcoord);
	float3 t1 = useTint ? t0.xyz * tint.xyz : t0.xyz;
	return float4(pow(i.vface >= 0 ? t1 : 1 - t1, gamma), useTint ? t0.w * tint.w : t0.w);
}
