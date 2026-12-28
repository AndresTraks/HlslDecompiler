float4 bones[16];
float4x4 wvp;

struct VS_IN
{
	float4 blendindices : BLENDINDICES;
	float4 blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : POSITION
{
	float4 t0 = 0;
	[unroll]
	for (int j = 0; j < 3; j++) {
		t0 += bones[i.blendindices[j]] * i.blendweight[j];
	}
	return mul(t0, wvp);
}
