
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

[Authorize(Roles = "Admin")]
public class HizmetlerController : Controller
{
    private readonly ApplicationDbContext _context;

    public HizmetlerController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: HIZMETS
    public async Task<IActionResult> Index()    
    {
        return View(await _context.Hizmetler.ToListAsync());
    }

    // GET: HIZMETS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hizmet = await _context.Hizmetler
            .FirstOrDefaultAsync(m => m.Id == id);
        if (hizmet == null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    // GET: HIZMETS/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: HIZMETS/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Ad,Aciklama,SureDakika,Ucret,VeterinerHizmetler")] Hizmet hizmet)
    {
        if (ModelState.IsValid)
        {
            _context.Add(hizmet);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(hizmet);
    }

    // GET: HIZMETS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
        {
            return NotFound();
        }
        return View(hizmet);
    }

    // POST: HIZMETS/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,VeterinerHizmetler")] Hizmet hizmet)
    {
        if (id != hizmet.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(hizmet);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!HizmetExists(hizmet.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(hizmet);
    }

    // GET: HIZMETS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hizmet = await _context.Hizmetler
            .FirstOrDefaultAsync(m => m.Id == id);
        if (hizmet == null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    // POST: HIZMETS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet != null)
        {
            _context.Hizmetler.Remove(hizmet);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool HizmetExists(int? id)
    {
        return _context.Hizmetler.Any(e => e.Id == id);
    }
}
