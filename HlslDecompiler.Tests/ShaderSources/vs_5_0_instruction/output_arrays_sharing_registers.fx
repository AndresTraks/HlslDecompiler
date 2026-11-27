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
	o.uv[0].x = i.a.x;
	o.weight[0].x = i.a.z;
	o.uv[0].y = i.b.x * 2 + 0;
	o.weight[0].y = i.b.z * 1 + 1;
	o.uv[1].x = i.a.y;
	o.weight[1].x = i.a.w;
	o.uv[1].y = i.b.y * 2 + 0;
	o.weight[1].y = i.b.w * 1 + 1;

	return o;
}
