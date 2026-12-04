
[HttpPost("{id}/Compile")]
public async Task<IActionResult> CompileModel(
    int id,
    [FromQuery] string provider = "All")
{
    await mediator.Send(
        new CompileModelCommand(id, provider)
    );

    return Ok(new
    {
        Message = "ModelCompiler started",
        EntityMetaModelId = id,
        Provider = provider
    });
}
