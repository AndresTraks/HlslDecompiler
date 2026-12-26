float4x4 wvp;
float4 lights[4];
float4 colors[4];
int count;
bool useFog;
float4 fog;

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
};

struct VS_OUT
{
	float4 color : COLOR;
	float fog : FOG;
	float4 position : POSITION;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 t0 = 0;
	for (int i_ = 0; i_ < count; i_++) {
		float t1 = saturate(dot(lights[i_].xyz, i.normal.xyz));
		t0 += t1 * colors[i_];
	}
	float t2 = saturate((fog.y - mul(i.position, wvp).z) * fog.x) - 1;
	o.color = t0;
	o.fog = t2 * useFog + 1;
	o.position = mul(i.position, wvp);

	return o;
}
