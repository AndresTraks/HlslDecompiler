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
	for (int j = 0; j < 4; j++) {
		t0 += i.blendweight[j] * mul(i.position, bones[j]);
	}
	return mul(t0, wvp);
}
