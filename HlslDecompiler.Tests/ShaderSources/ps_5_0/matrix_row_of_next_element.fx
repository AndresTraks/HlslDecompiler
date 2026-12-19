cbuffer C : register(b0)
{
	float4x4 m[4];
	float split;
};

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	int t0 = texcoord.w < split ? 0 : 4;
	return float4(dot(texcoord, transpose(m[t0 / 4])[2]), dot(texcoord, transpose(m[t0 / 4 + 1])[2]), 0, 1);
}
