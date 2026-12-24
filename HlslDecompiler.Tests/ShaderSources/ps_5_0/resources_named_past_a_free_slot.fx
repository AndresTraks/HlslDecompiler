SamplerState s;
SamplerState p : register(s2);
SamplerState q : register(s3);
Texture2D<float> a;
Texture2D b : register(t2);
Texture2D<float> c : register(t5);
Texture2D<float> d : register(t6);

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	return a.Sample(s, texcoord) * b.Sample(p, texcoord) + c.Sample(q, texcoord) - d.Sample(s, 2 * texcoord);
}
