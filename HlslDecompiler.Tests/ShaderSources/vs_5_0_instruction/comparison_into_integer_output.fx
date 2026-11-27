struct VS_IN
{
	float4 position : POSITION;
	uint2 cell : CELL;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	int2 inside : INSIDE;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	o.sv_position = i.position;
	o.inside = (i.cell.xy != int2(0, 0)) ? -1 : 0;

	return o;
}
