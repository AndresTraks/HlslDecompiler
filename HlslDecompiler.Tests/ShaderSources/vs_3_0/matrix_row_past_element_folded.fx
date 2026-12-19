float4x4 m[8];

struct VS_IN
{
	float4 position : POSITION;
	float4 blendindices : BLENDINDICES;
};

float4 main(VS_IN i) : POSITION
{
	float t0 = trunc(i.blendindices.x);
	return float4(dot(i.position, transpose(m[t0])[2]), dot(i.position, transpose(m[t0 + 1])[2]), 0, 1);
}
