float4x4 wvp;
float4 k;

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

	o.position = mul(i.position, wvp);
	o.color = float4(i.color.x < 0 ? i.color.y < 0 ? k.x : k.y : k.z, clamp(i.color.x, k.x, max(i.color.y, k.y)), lerp(k.x, k.y, i.color.w) * step(k.z, i.color.z), -(i.color.x - i.color.y) * (k.w - i.color.z));

	return o;
}
