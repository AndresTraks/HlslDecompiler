struct VS_IN
{
	float4 position : POSITION;
	float4 a : A;
	float4 b : B;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float2 uv[2] : UV;
	row_major float2x2 weight : WEIGHT;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	o.sv_position = i.position;
	o.uv[0] = float2(i.a.x, 2 * i.b.x);
	o.weight[0] = float2(i.a.z, i.b.z + 1);
	o.uv[1] = float2(i.a.y, 2 * i.b.y);
	o.weight[1] = float2(i.a.w, i.b.w + 1);

	return o;
}
