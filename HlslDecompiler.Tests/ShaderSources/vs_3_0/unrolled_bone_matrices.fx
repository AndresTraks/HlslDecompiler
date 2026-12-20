float4x4 wvp : register(c0);
float4x4 bones[4] : register(c4);

struct VS_IN
{
	float4 position : POSITION;
	float4 blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : POSITION
{
	float4 t0 = 0;
	[unroll]
	for (int i_ = 0; i_ < 4; i_++) {
		t0 += i.blendweight[i_] * mul(i.position, bones[i_]);
	}
	return mul(t0, wvp);
}
