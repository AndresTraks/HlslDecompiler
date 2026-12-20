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
	int t0 = 0;
	float3 t1 = 0;
	while (t0 < 3) {
		uint t2 = i.blendindices[t0];
		t1 = t1 + mul(float3x4(bones.Load(3 * t2), bones.Load(3 * t2 + 1), bones.Load(3 * t2 + 2)), i.position) * i.blendweight[t0];
		t0 = t0 + 1;
	}
	return mul(float4(t1, 1), viewProjection);
}
