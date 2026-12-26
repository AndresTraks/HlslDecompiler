float4x4 wvp;
float time;
float4 wave;

struct VS_IN
{
	float4 position : POSITION;
	float4 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 color : COLOR;
	float4 position : POSITION;
	float2 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float t0 = frac(i.position.x * wave.x + time);
	float t1 = t0 < 0.5 ? t0 : 1 - t0;
	float t2 = t1 * wave.y + i.position.y;
	o.color = float4(exp2(t1), log2(wave.z), t2 >= wave.w, max(t1, 0.25));
	o.position = mul(float4(i.position.x, t2, i.position.zw), wvp);
	o.texcoord = float2(i.texcoord.x + frac(0.100000001 * time), i.texcoord.y);

	return o;
}
