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
	for (int i_ = 0; i_ < 3; i_++) {
		t0 += bones[i.blendindices[i_]] * i.blendweight[i_];
	}
	return mul(t0, wvp);
}
