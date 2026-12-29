float4x4 viewProjection;

Buffer<float4> bones;

struct VS_IN
{
	float4 position : POSITION;
	float4 blendweight : BLENDWEIGHT;
	uint4 blendindices : BLENDINDICES;
};

float4 main(VS_IN i) : SV_Position
{
	float3 t0 = 0;
	[loop]
	for (int j = 0; j < 3; j++) {
		uint t2 = i.blendindices[j];
		t0 += mul(float3x4(bones.Load(3 * t2), bones.Load(3 * t2 + 1), bones.Load(3 * t2 + 2)), i.position) * i.blendweight[j];
	}
	return mul(float4(t0, 1), viewProjection);
}
