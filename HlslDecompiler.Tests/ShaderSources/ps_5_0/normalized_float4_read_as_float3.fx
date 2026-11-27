SamplerState Linear;
Texture2D NormalHeight;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = NormalHeight.Sample(Linear, i.texcoord);
	float4 t1 = 2 * t0 - 1;
	return saturate(dot(t1.xyz * rsqrt(dot(t1, t1)), normalize(i.texcoord1)));
}
