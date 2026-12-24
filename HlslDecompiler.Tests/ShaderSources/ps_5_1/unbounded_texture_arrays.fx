cbuffer C : register(b0)
{
	uint index;
	uint shadowIndex;
};

SamplerState s;
Texture2D albedo;
Texture2D textures[] : register(t0, space1);
Texture2D<float> shadows[] : register(t0, space2);

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float t0 = shadows[shadowIndex].Sample(s, texcoord).x;
	float4 t1 = textures[3].Sample(s, 0.5 * texcoord);
	float4 t2 = textures[index].Sample(s, texcoord);
	return (t2 * albedo.Sample(s, texcoord) + t1) * t0;
}
