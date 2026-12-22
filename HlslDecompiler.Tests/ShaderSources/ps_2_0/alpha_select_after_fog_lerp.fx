float4 fogColour;
sampler2D tex;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float4 t0 = tex2D(tex, i.texcoord);
	float t1 = dot(float3(0.300000012, 0.589999974, 0.109999999), t0.xyz);
	return 0.5 - t0.w >= 0 ? 0 : float4(lerp(fogColour.xyz, lerp(t0.xyz, t1, 0.5), i.texcoord1), t0.w);
}
