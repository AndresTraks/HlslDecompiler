bool doubled : register(b0);
int repeats : register(i0);
float4x4 wvp;
bool flipped;

struct VS_IN
{
	float4 position : POSITION;
	float4 color : COLOR;
};

struct VS_OUT
{
	float4 position : POSITION;
	float4 color : COLOR;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float t0 = -2 * i.position.y * flipped + i.position.y;
	o.position = mul(float4(i.position.x, t0, i.position.zw), wvp);
	if (doubled) {
		float4 t1 = i.color;
		for (int i_ = 0; i_ < repeats; i_++) {
			t1 *= 2;
		}
		o.color = t1;
	} else {
		o.color = i.color;
	}

	return o;
}
