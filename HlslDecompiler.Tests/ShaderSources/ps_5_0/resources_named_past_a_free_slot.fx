SamplerState s;
SamplerState p : register(s2);
SamplerState q : register(s3);
Texture2D<float> a;
Texture2D b : register(t2);
Texture2D<float> c : register(t5);
Texture2D<float> d : register(t6);

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float t0 = a.Sample(s, texcoord).x;
	float t1 = c.Sample(q, texcoord).x;
	float t2 = d.Sample(s, 2 * texcoord).x;
	return t0 * b.Sample(p, texcoord) + t1 - t2;
}
